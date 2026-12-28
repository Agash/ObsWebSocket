using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Connection;

/// <summary>One identified connection to OBS, from opening the socket until it ends.</summary>
/// <remarks>
/// Whoever waits for an answer also waits for <see cref="Completion"/>, so the end of the connection reaches every
/// caller without a list of them.
/// </remarks>
internal sealed class ObsConnection : IAsyncDisposable
{
    /// <summary>The version of the remote procedure calls this library is written for.</summary>
    private const int RpcVersion = 1;

    private const int InitialBufferSize = 8 * 1024;
    private const int LargestKeptBuffer = 1024 * 1024;
    private static readonly TimeSpan s_closeTimeout = TimeSpan.FromSeconds(2);

    private readonly WebSocket _socket;
    private readonly ObsWireFormat _format;
    private readonly int _maxMessageBytes;
    private readonly ConnectionServices _services;
    private readonly ILogger _logger;
    private readonly Action<EventMessage> _onEvent;
    private readonly CancellationTokenSource _closed = new();
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private readonly SemaphoreSlim _reidentifyGate = new(1, 1);
    private readonly ConcurrentDictionary<string, TaskCompletionSource<ServerMessage>> _pending =
        new(StringComparer.Ordinal);
    private readonly TaskCompletionSource<HelloPayload> _hello = NewReply<HelloPayload>();
    private readonly TaskCompletionSource<Exception?> _completion = NewReply<Exception?>();
    private TaskCompletionSource<IdentifiedMessage> _identified = NewReply<IdentifiedMessage>();
    private Task _receiving = Task.CompletedTask;
    private int _closing;
    private int _disposed;

    private ObsConnection(
        WebSocket socket,
        ObsConnectionSettings settings,
        ConnectionServices services,
        Action<EventMessage> onEvent
    )
    {
        _socket = socket;
        _format = ObsWireFormat.Of(settings.Format);
        _maxMessageBytes = settings.MaxIncomingMessageBytes;
        _services = services;
        _logger = services.Logger;
        _onEvent = onEvent;
        EventSubscriptions = settings.EventSubscriptions;
    }

    /// <summary>Gets a task that ends with the connection, with the reason unless this side closed it.</summary>
    public Task<Exception?> Completion => _completion.Task;

    public bool IsOpen => !Completion.IsCompleted && _socket.State == WebSocketState.Open;

    public int NegotiatedRpcVersion { get; private set; }

    public EventSubscription EventSubscriptions { get; private set; }

    /// <summary>Connects, answers the greeting and waits until OBS accepts.</summary>
    /// <exception cref="AuthenticationFailureException">OBS wants a password, or another one.</exception>
    /// <exception cref="ConnectionAttemptFailedException">Anything else went wrong.</exception>
    public static async Task<ObsConnection> OpenAsync(
        ObsConnectionSettings settings,
        ConnectionServices services,
        Action<EventMessage> onEvent,
        CancellationToken cancellationToken
    )
    {
        WebSocket socket = await OpenSocketAsync(settings, services, cancellationToken)
            .ConfigureAwait(false);
        services.Logger.LogSocketOpened(socket.SubProtocol ?? "(none)");
        ObsConnection connection = new(socket, settings, services, onEvent);
        try
        {
            connection._receiving = Task.Run(connection.ReceiveAsync, CancellationToken.None);
            await connection.IdentifyAsync(settings, cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch (Exception exception)
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw exception switch
            {
                OperationCanceledException or AuthenticationFailureException => exception,
                ObsWebSocketNotConnectedException
                {
                    InnerException: AuthenticationFailureException rejected
                } => rejected,
                ObsWebSocketNotConnectedException { InnerException: { } reason } =>
                    new ConnectionAttemptFailedException(
                        $"The handshake with OBS failed: {reason.Message}",
                        reason
                    ),
                _ => new ConnectionAttemptFailedException(
                    $"The handshake with OBS failed: {exception.Message}",
                    exception
                ),
            };
        }
    }

    public async Task<ObsRequestResult> SendRequestAsync(
        RequestMessage request,
        TimeSpan timeout,
        CancellationToken cancellationToken
    )
    {
        ResponseMessage response = await ExchangeAsync<ResponseMessage>(
                request.RequestId,
                request,
                timeout,
                cancellationToken
            )
            .ConfigureAwait(false);
        return response.Result;
    }

    public async Task<IReadOnlyList<ObsRequestResult>> SendBatchAsync(
        BatchMessage batch,
        TimeSpan timeout,
        CancellationToken cancellationToken
    )
    {
        BatchResponseMessage response = await ExchangeAsync<BatchResponseMessage>(
                batch.BatchId,
                batch,
                timeout,
                cancellationToken
            )
            .ConfigureAwait(false);
        return response.Results;
    }

    /// <summary>Changes the subscriptions. The answer carries no ID, so only one change runs at a time.</summary>
    public async Task ReidentifyAsync(
        EventSubscription? eventSubscriptions,
        TimeSpan timeout,
        CancellationToken cancellationToken
    )
    {
        await _reidentifyGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            TaskCompletionSource<IdentifiedMessage> identified = NewReply<IdentifiedMessage>();
            _ = Interlocked.Exchange(ref _identified, identified);
            IdentifiedMessage accepted = await WithinAsync(
                    async token =>
                    {
                        await SendAsync(new ReidentifyMessage(eventSubscriptions), token)
                            .ConfigureAwait(false);
                        return await ReplyAsync(identified.Task, token).ConfigureAwait(false);
                    },
                    timeout,
                    "The change of the event subscriptions",
                    cancellationToken
                )
                .ConfigureAwait(false);
            NegotiatedRpcVersion = accepted.NegotiatedRpcVersion;
            EventSubscriptions = eventSubscriptions ?? EventSubscriptions;
        }
        finally
        {
            _ = _reidentifyGate.Release();
        }
    }

    /// <summary>Says goodbye to OBS and closes the socket. It never takes longer than a few seconds.</summary>
    public async Task CloseAsync(WebSocketCloseStatus status, string description)
    {
        _ = Interlocked.Exchange(ref _closing, 1);
        using (CancellationTokenSource timeout = new(s_closeTimeout, _services.TimeProvider))
        {
            try
            {
                await _sendGate.WaitAsync(timeout.Token).ConfigureAwait(false);
                try
                {
                    if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                    {
                        await _socket
                            .CloseOutputAsync(status, description, timeout.Token)
                            .ConfigureAwait(false);
                    }
                }
                finally
                {
                    _ = _sendGate.Release();
                }

                await _receiving.WaitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (Exception exception) when (IsSocketFailure(exception))
            {
                _logger.LogCloseUnanswered(exception);
            }
        }

        await DisposeAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _ = Interlocked.Exchange(ref _closing, 1);
        await _closed.CancelAsync().ConfigureAwait(false);
        _socket.Abort();
        await _receiving.ConfigureAwait(false);
        _socket.Dispose();
        _closed.Dispose();

        // The gates stay undisposed: a caller may still be leaving one, and neither holds a handle.
    }

    private static TaskCompletionSource<T> NewReply<T>() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static bool IsSocketFailure(Exception exception) =>
        exception
            is WebSocketException
                or OperationCanceledException
                or ObjectDisposedException
                or InvalidOperationException
                or IOException;

    private static async Task<WebSocket> OpenSocketAsync(
        ObsConnectionSettings settings,
        ConnectionServices services,
        CancellationToken cancellationToken
    )
    {
        using CancellationTokenSource timeout = new(
            settings.HandshakeTimeout,
            services.TimeProvider
        );
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeout.Token
        );
        try
        {
            return await services
                .Connector.ConnectAsync(
                    settings.ServerUri,
                    ObsWireFormat.Of(settings.Format).SubProtocol,
                    either.Token
                )
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ConnectionAttemptFailedException(
                timeout.IsCancellationRequested
                    ? $"OBS at {settings.ServerUri} did not answer within {settings.HandshakeTimeout.TotalSeconds:0.#} s."
                    : $"Could not connect to OBS at {settings.ServerUri}: {exception.Message}",
                exception
            );
        }
    }

    private async Task IdentifyAsync(
        ObsConnectionSettings settings,
        CancellationToken cancellationToken
    )
    {
        HelloPayload hello = await WithinAsync(
                token => ReplyAsync(_hello.Task, token),
                settings.HandshakeTimeout,
                "The greeting",
                cancellationToken
            )
            .ConfigureAwait(false);
        _logger.LogGreeted(hello.ObsWebSocketVersion, hello.RpcVersion);

        string? authentication = null;
        if (hello.Authentication is { } challenge)
        {
            authentication = string.IsNullOrEmpty(settings.Password)
                ? throw new AuthenticationFailureException(
                    "OBS asks for a password, and none is set."
                )
                : AuthenticationHelper.GenerateAuthenticationString(
                    challenge.Salt,
                    challenge.Challenge,
                    settings.Password
                );
        }

        IdentifiedMessage identified = await WithinAsync(
                async token =>
                {
                    await SendAsync(
                            new IdentifyMessage(
                                Math.Min(hello.RpcVersion, RpcVersion),
                                authentication,
                                settings.EventSubscriptions
                            ),
                            token
                        )
                        .ConfigureAwait(false);
                    return await ReplyAsync(_identified.Task, token).ConfigureAwait(false);
                },
                settings.HandshakeTimeout,
                "The identification",
                cancellationToken
            )
            .ConfigureAwait(false);
        NegotiatedRpcVersion = identified.NegotiatedRpcVersion;
    }

    private async Task<TReply> ExchangeAsync<TReply>(
        string id,
        ClientMessage message,
        TimeSpan timeout,
        CancellationToken cancellationToken
    )
        where TReply : ServerMessage
    {
        TaskCompletionSource<ServerMessage> answer = NewReply<ServerMessage>();
        _pending[id] = answer;
        try
        {
            ServerMessage reply = await WithinAsync(
                    async token =>
                    {
                        await SendAsync(message, token).ConfigureAwait(false);
                        return await ReplyAsync(answer.Task, token).ConfigureAwait(false);
                    },
                    timeout,
                    message is RequestMessage request
                        ? $"Request '{request.Request.RequestType}' ({id})"
                        : $"Batch {id}",
                    cancellationToken
                )
                .ConfigureAwait(false);
            return reply as TReply
                ?? throw new ObsWebSocketException($"OBS answered {id} with the wrong message.");
        }
        finally
        {
            _ = _pending.TryRemove(id, out _);
        }
    }

    /// <summary>Runs an exchange with a time limit that says so when it is reached.</summary>
    private async Task<T> WithinAsync<T>(
        Func<CancellationToken, Task<T>> exchange,
        TimeSpan timeout,
        string description,
        CancellationToken cancellationToken
    )
    {
        using CancellationTokenSource limit = new(timeout, _services.TimeProvider);
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            limit.Token
        );
        try
        {
            return await exchange(either.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new ObsWebSocketTimeoutException(
                $"{description} was not answered within {timeout.TotalSeconds:0.#} s.",
                exception
            );
        }
    }

    /// <summary>Waits for an answer or the end of the connection, whichever comes first.</summary>
    private async Task<T> ReplyAsync<T>(Task<T> reply, CancellationToken cancellationToken)
    {
        _ = await Task.WhenAny(reply, Completion)
            .WaitAsync(cancellationToken)
            .ConfigureAwait(false);
        return reply.IsCompleted
            ? await reply.ConfigureAwait(false)
            : throw Ended(await Completion.ConfigureAwait(false));
    }

    private static ObsWebSocketNotConnectedException Ended(Exception? reason) =>
        new(
            reason is null
                ? "The client disconnected from OBS before the answer arrived."
                : $"The connection to OBS ended before the answer arrived: {reason.Message}",
            reason
        );

    private async Task SendAsync(ClientMessage message, CancellationToken cancellationToken)
    {
        ReadOnlyMemory<byte> bytes = Encode(message);
        await _sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (Completion.IsCompleted)
            {
                throw Ended(await Completion.ConfigureAwait(false));
            }

            // Cancelling a send aborts the whole WebSocket, so the token of one caller stays out of it.
            await _socket
                .SendAsync(bytes, _format.MessageType, endOfMessage: true, _closed.Token)
                .ConfigureAwait(false);
            _logger.LogMessageSent(message.OpCode);
        }
        catch (Exception exception) when (IsSocketFailure(exception))
        {
            throw new ObsWebSocketNotConnectedException(
                $"Could not send to OBS: {exception.Message}",
                exception
            );
        }
        finally
        {
            _ = _sendGate.Release();
        }
    }

    private ReadOnlyMemory<byte> Encode(ClientMessage message)
    {
        try
        {
            return _format.Write(message);
        }
        catch (Exception exception) when (ObsWireFormat.IsUnreadable(exception))
        {
            string subject = message is RequestMessage request
                ? $"the data of '{request.Request.RequestType}'"
                : $"a {message.OpCode} message";
            throw new ObsWebSocketSerializationException(
                $"Could not write {subject}: {exception.Message}",
                exception
            );
        }
    }

    private async Task ReceiveAsync()
    {
        Exception? reason;
        byte[] buffer = ArrayPool<byte>.Shared.Rent(InitialBufferSize);
        try
        {
            while (true)
            {
                int length = 0;
                ValueWebSocketReceiveResult part;
                do
                {
                    if (length == buffer.Length)
                    {
                        buffer = Resize(buffer, length, length * 2);
                    }

                    part = await _socket
                        .ReceiveAsync(buffer.AsMemory(length), _closed.Token)
                        .ConfigureAwait(false);
                    length += part.Count;
                    if (length > _maxMessageBytes)
                    {
                        throw new ObsWebSocketMessageTooLargeException(_maxMessageBytes, length);
                    }
                } while (!part.EndOfMessage);

                if (part.MessageType == WebSocketMessageType.Close)
                {
                    reason = await AcceptCloseAsync().ConfigureAwait(false);
                    break;
                }

                // Payloads are read after the buffer has moved on, so each message owns its bytes.
                Handle(buffer.AsSpan(0, length).ToArray());
                if (buffer.Length > LargestKeptBuffer)
                {
                    buffer = Resize(buffer, 0, InitialBufferSize);
                }
            }
        }
        catch (Exception exception)
        {
            reason = exception;
        }

        ArrayPool<byte>.Shared.Return(buffer);
        if (Volatile.Read(ref _closing) != 0)
        {
            _logger.LogConnectionClosed();
            reason = null;
        }
        else
        {
            _logger.LogConnectionEnded(reason);
        }

        _ = _completion.TrySetResult(reason);
    }

    private static byte[] Resize(byte[] buffer, int length, int size)
    {
        byte[] resized = ArrayPool<byte>.Shared.Rent(size);
        buffer.AsSpan(0, length).CopyTo(resized);
        ArrayPool<byte>.Shared.Return(buffer);
        return resized;
    }

    private void Handle(ReadOnlyMemory<byte> bytes)
    {
        ServerMessage message;
        try
        {
            message = _format.Read(bytes);
        }
        catch (ObsWebSocketSerializationException exception)
        {
            _logger.LogMessageUnreadable(exception, bytes.Length);
            _services.Metrics.MessagesDropped.Add(
                1,
                new TagList { { "obsws.drop_reason", "undeserializable" } }
            );
            return;
        }

        switch (message)
        {
            case HelloMessage hello:
                _ = _hello.TrySetResult(hello.Payload);
                break;
            case IdentifiedMessage identified:
                _ = Volatile.Read(ref _identified).TrySetResult(identified);
                break;
            case EventMessage @event:
                _onEvent(@event);
                break;
            case ResponseMessage response:
                Answer(response.Result.RequestId, response);
                break;
            case BatchResponseMessage response:
                Answer(response.BatchId, response);
                break;
            case UnknownMessage unknown:
                _logger.LogUnknownMessage(unknown.OpCode);
                break;
        }
    }

    private void Answer(string id, ServerMessage message)
    {
        if (_pending.TryRemove(id, out TaskCompletionSource<ServerMessage>? answer))
        {
            _ = answer.TrySetResult(message);
        }
        else
        {
            _logger.LogAnswerUnexpected(id);
        }
    }

    private async Task<Exception> AcceptCloseAsync()
    {
        WebSocketCloseStatus? status = _socket.CloseStatus;
        string message =
            $"OBS closed the connection with status {(int?)status} ({(WebSocketCloseCode?)(int?)status}): "
            + (_socket.CloseStatusDescription is { Length: > 0 } text ? text : "no reason given");
        if (_socket.State == WebSocketState.CloseReceived)
        {
            using CancellationTokenSource timeout = new(s_closeTimeout, _services.TimeProvider);
            try
            {
                await _socket
                    .CloseOutputAsync(
                        WebSocketCloseStatus.NormalClosure,
                        statusDescription: null,
                        timeout.Token
                    )
                    .ConfigureAwait(false);
            }
            catch (Exception exception) when (IsSocketFailure(exception))
            {
                _logger.LogCloseUnanswered(exception);
            }
        }

        // Wrong credentials stay wrong, so this one must not be retried.
        return (int?)status == (int)WebSocketCloseCode.AuthenticationFailed
            ? new AuthenticationFailureException(message)
            : new ObsWebSocketException(message);
    }
}
