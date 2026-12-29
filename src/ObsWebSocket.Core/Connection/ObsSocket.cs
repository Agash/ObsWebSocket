using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Connection;

/// <summary>The WebSocket to OBS: whole messages in both directions, and the goodbye of either side.</summary>
[SuppressMessage(
    "Usage",
    "CA2213:Disposable fields should be disposed",
    Justification = "A caller may still be leaving the gate, and it holds no handle."
)]
internal sealed class ObsSocket : IDisposable
{
    private const int InitialBufferSize = 8 * 1024;
    private const int LargestKeptBuffer = 1024 * 1024;

    private readonly WebSocket _socket;
    private readonly int _maxMessageBytes;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _aborted = new();
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private byte[] _buffer = ArrayPool<byte>.Shared.Rent(InitialBufferSize);

    private ObsSocket(WebSocket socket, int maxMessageBytes, ConnectionServices services)
    {
        _socket = socket;
        _maxMessageBytes = maxMessageBytes;
        _timeProvider = services.TimeProvider;
        _logger = services.Logger;
    }

    /// <summary>Gets how long either side has for its part of the goodbye.</summary>
    public static TimeSpan CloseTimeout { get; } = TimeSpan.FromSeconds(2);

    public bool IsOpen => _socket.State == WebSocketState.Open;

    /// <exception cref="ConnectionAttemptFailedException">OBS cannot be reached or did not answer in time.</exception>
    public static async Task<ObsSocket> OpenAsync(
        ObsConnectionSettings settings,
        ConnectionServices services,
        CancellationToken cancellationToken
    )
    {
        using CancellationTokenSource timeout = new(
            settings.HandshakeTimeout,
            services.TimeProvider
        );
        using var either = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeout.Token
        );
        try
        {
            WebSocket socket = await services
                .Connector.ConnectAsync(
                    settings.ServerUri,
                    ObsWireFormat.Of(settings.Format).SubProtocol,
                    either.Token
                )
                .ConfigureAwait(false);
            services.Logger.LogSocketOpened(socket.SubProtocol ?? "(none)");
            return new ObsSocket(socket, settings.MaxIncomingMessageBytes, services);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ConnectionAttemptFailedException(
                timeout.IsCancellationRequested
                    ? $"OBS at {settings.ServerUri} did not answer within {settings.HandshakeTimeout.InSeconds()}."
                    : $"Could not connect to OBS at {settings.ServerUri}: {exception.Message}",
                exception
            );
        }
    }

    /// <summary>Whether an exception says that the socket is broken or closed.</summary>
    public static bool IsFailure(Exception exception) =>
        exception
            is WebSocketException
                or OperationCanceledException
                or ObjectDisposedException
                or InvalidOperationException
                or IOException;

    /// <exception cref="ObsWebSocketNotConnectedException">The socket is broken or closed.</exception>
    public async Task SendAsync(
        ReadOnlyMemory<byte> message,
        WebSocketMessageType type,
        CancellationToken cancellationToken
    )
    {
        await _sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Cancelling a send aborts the whole WebSocket, so the token of one caller stays out of it.
            await _socket
                .SendAsync(message, type, endOfMessage: true, _aborted.Token)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (IsFailure(exception))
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

    /// <summary>Waits for the next message. Only one caller may wait at a time.</summary>
    /// <returns>The message in an array of its own: its payloads are read after the next message has arrived.</returns>
    /// <exception cref="AuthenticationFailureException">OBS closed the connection over the password.</exception>
    /// <exception cref="ObsWebSocketMessageTooLargeException">The message is larger than the options allow.</exception>
    /// <exception cref="ObsWebSocketException">OBS closed the connection.</exception>
    public async Task<byte[]> ReceiveAsync()
    {
        // One buffer for all messages. A stream per message (WebSocketStream) would be no faster: the kind of a message
        // is read before its content, so all of it has to be in memory.
        int length = 0;
        ValueWebSocketReceiveResult part;
        do
        {
            if (length == _buffer.Length)
            {
                ReplaceBuffer(length * 2, length);
            }

            part = await _socket
                .ReceiveAsync(_buffer.AsMemory(length), _aborted.Token)
                .ConfigureAwait(false);
            length += part.Count;
            if (length > _maxMessageBytes)
            {
                throw new ObsWebSocketMessageTooLargeException(_maxMessageBytes, length);
            }
        } while (!part.EndOfMessage);

        if (part.MessageType == WebSocketMessageType.Close)
        {
            throw await AcceptCloseAsync().ConfigureAwait(false);
        }

        byte[] message = _buffer.AsSpan(0, length).ToArray();
        if (_buffer.Length > LargestKeptBuffer)
        {
            ReplaceBuffer(InitialBufferSize, keep: 0);
        }

        return message;
    }

    /// <summary>Says goodbye to OBS, whose answer ends <see cref="ReceiveAsync"/>.</summary>
    public async Task SayGoodbyeAsync(
        WebSocketCloseStatus status,
        string description,
        CancellationToken cancellationToken
    )
    {
        await _sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await _socket
                    .CloseOutputAsync(status, description, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            _ = _sendGate.Release();
        }
    }

    /// <summary>Ends whatever is still being sent or received.</summary>
    public async Task AbortAsync()
    {
        await _aborted.CancelAsync().ConfigureAwait(false);
        _socket.Abort();
    }

    /// <summary>Releases the socket. Nobody may be receiving any more.</summary>
    public void Dispose()
    {
        _socket.Dispose();
        _aborted.Dispose();
        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = [];
    }

    private void ReplaceBuffer(int size, int keep)
    {
        byte[] replacement = ArrayPool<byte>.Shared.Rent(size);
        _buffer.AsSpan(0, keep).CopyTo(replacement);
        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = replacement;
    }

    private async Task<Exception> AcceptCloseAsync()
    {
        int status = (int)(_socket.CloseStatus ?? WebSocketCloseStatus.Empty);
        string message = string.Create(
            CultureInfo.InvariantCulture,
            $"OBS closed the connection with status {status} ({(WebSocketCloseCode)status}): {(_socket.CloseStatusDescription is { Length: > 0 } text ? text : "no reason given")}"
        );
        using CancellationTokenSource timeout = new(CloseTimeout, _timeProvider);
        try
        {
            await SayGoodbyeAsync(WebSocketCloseStatus.NormalClosure, string.Empty, timeout.Token)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (IsFailure(exception))
        {
            _logger.LogCloseUnanswered(exception);
        }

        // Wrong credentials stay wrong, so this one must not be retried.
        return status == (int)WebSocketCloseCode.AuthenticationFailed
            ? new AuthenticationFailureException(message)
            : new ObsWebSocketException(message);
    }
}
