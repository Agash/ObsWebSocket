using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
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
[SuppressMessage(
    "Usage",
    "CA2213:Disposable fields should be disposed",
    Justification = "A caller may still be leaving the gate, and it holds no handle."
)]
internal sealed class ObsConnection : IAsyncDisposable
{
    /// <summary>The version of the remote procedure calls this library is written for.</summary>
    private const int RpcVersion = 1;

    private readonly ObsSocket _socket;
    private readonly ObsWireFormat _format;
    private readonly ConnectionServices _services;
    private readonly ILogger _logger;
    private readonly Action<EventMessage> _onEvent;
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
        ObsSocket socket,
        ObsConnectionSettings settings,
        ConnectionServices services,
        Action<EventMessage> onEvent
    )
    {
        _socket = socket;
        _format = ObsWireFormat.Of(settings.Format);
        _services = services;
        _logger = services.Logger;
        _onEvent = onEvent;
        EventSubscriptions = settings.EventSubscriptions;
    }

    /// <summary>Gets a task that ends with the connection, with the reason unless this side closed it.</summary>
    public Task<Exception?> Completion => _completion.Task;

    public bool IsOpen => !Completion.IsCompleted && _socket.IsOpen;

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
        ObsSocket socket = await ObsSocket
            .OpenAsync(settings, services, cancellationToken)
            .ConfigureAwait(false);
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
        using (
            CancellationTokenSource timeout = new(ObsSocket.CloseTimeout, _services.TimeProvider)
        )
        {
            try
            {
                await _socket
                    .SayGoodbyeAsync(status, description, timeout.Token)
                    .ConfigureAwait(false);
                await _receiving.WaitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (Exception exception) when (ObsSocket.IsFailure(exception))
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
        await _socket.AbortAsync().ConfigureAwait(false);
        await _receiving.ConfigureAwait(false);
        _socket.Dispose();
    }

    private static TaskCompletionSource<T> NewReply<T>() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static ObsWebSocketNotConnectedException Ended(Exception? reason) =>
        new(
            reason is null
                ? "The client disconnected from OBS before the answer arrived."
                : $"The connection to OBS ended before the answer arrived: {reason.Message}",
            reason
        );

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
        using var either = CancellationTokenSource.CreateLinkedTokenSource(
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
                $"{description} was not answered within {timeout.InSeconds()}.",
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

    private async Task SendAsync(ClientMessage message, CancellationToken cancellationToken)
    {
        ReadOnlyMemory<byte> bytes = Encode(message);
        if (Completion.IsCompleted)
        {
            throw Ended(await Completion.ConfigureAwait(false));
        }

        await _socket
            .SendAsync(bytes, _format.MessageType, cancellationToken)
            .ConfigureAwait(false);
        _logger.LogMessageSent(message.OpCode);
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

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Whatever ends the receiving ends the connection, and is its reason."
    )]
    private async Task ReceiveAsync()
    {
        Exception? reason;
        try
        {
            while (true)
            {
                Handle(await _socket.ReceiveAsync().ConfigureAwait(false));
            }
        }
        catch (Exception exception)
        {
            reason = exception;
        }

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
}
