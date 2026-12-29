using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using MessagePack;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>The client's end of a WebSocket whose other end is a <see cref="FakeObsServer"/>.</summary>
/// <param name="subProtocol">The format to speak.</param>
/// <param name="received">Is given each message of the client, as JSON.</param>
internal sealed class FakeObsSocket(string subProtocol, Action<string> received) : WebSocket
{
    private readonly Channel<byte[]?> _incoming = Channel.CreateUnbounded<byte[]?>();
    private readonly CancellationTokenSource _aborted = new();
    private ReadOnlyMemory<byte> _rest;
    private WebSocketState _state = WebSocketState.Open;
    private WebSocketCloseStatus? _closeStatus;
    private string? _closeDescription;

    /// <summary>Gets or sets a value indicating whether the socket fails when the client sends.</summary>
    public bool BreakSends { get; set; }

    /// <summary>Gets or sets a value indicating whether the other side leaves the client's close unanswered.</summary>
    public bool IgnoreClose { get; set; }

    /// <summary>Gets what the client closed with.</summary>
    public (WebSocketCloseStatus Status, string? Description)? ClosedWith { get; private set; }

    public bool IsDisposed { get; private set; }

    public override WebSocketCloseStatus? CloseStatus => _closeStatus;

    public override string? CloseStatusDescription => _closeDescription;

    public override WebSocketState State => _state;

    public override string SubProtocol => subProtocol;

    private bool IsJson => subProtocol == "obswebsocket.json";

    /// <summary>Sends a message, given as JSON. Text that is no JSON goes out as it is.</summary>
    public void Push(string json)
    {
        byte[] bytes;
        try
        {
            bytes = IsJson
                ? Encoding.UTF8.GetBytes(json)
                : MessagePackSerializer.ConvertFromJson(json);
        }
        catch (Exception exception)
            when (exception is JsonException or MessagePackSerializationException)
        {
            bytes = Encoding.UTF8.GetBytes(json);
        }

        _ = _incoming.Writer.TryWrite(bytes);
    }

    public void CloseFromServer(WebSocketCloseStatus status, string? description)
    {
        _closeStatus = status;
        _closeDescription = description;
        _ = _incoming.Writer.TryWrite(item: null);
    }

    /// <summary>Ends the connection without a goodbye.</summary>
    public void Break() =>
        _ = _incoming.Writer.TryComplete(
            new WebSocketException(WebSocketError.ConnectionClosedPrematurely)
        );

    public override Task SendAsync(
        ArraySegment<byte> buffer,
        WebSocketMessageType messageType,
        bool endOfMessage,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (BreakSends)
        {
            throw new WebSocketException(WebSocketError.Faulted, "The wire is cut.");
        }

        Assert.AreEqual(
            IsJson ? WebSocketMessageType.Text : WebSocketMessageType.Binary,
            messageType
        );
        received(
            IsJson
                ? Encoding.UTF8.GetString(buffer)
                : MessagePackSerializer.ConvertToJson(buffer.ToArray())
        );
        return Task.CompletedTask;
    }

    public override async ValueTask<ValueWebSocketReceiveResult> ReceiveAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken
    )
    {
        if (_rest.IsEmpty)
        {
            using var ended = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                _aborted.Token
            );
            byte[]? next;
            try
            {
                next = await _incoming.Reader.ReadAsync(ended.Token);
            }
            catch (ChannelClosedException exception)
            {
                _state = WebSocketState.Aborted;
                throw exception.InnerException ?? exception;
            }

            if (next is null)
            {
                _state =
                    _state == WebSocketState.CloseSent
                        ? WebSocketState.Closed
                        : WebSocketState.CloseReceived;
                return new(0, WebSocketMessageType.Close, endOfMessage: true);
            }

            _rest = next;
        }

        int count = Math.Min(buffer.Length, _rest.Length);
        _rest[..count].CopyTo(buffer);
        _rest = _rest[count..];
        return new(
            count,
            IsJson ? WebSocketMessageType.Text : WebSocketMessageType.Binary,
            _rest.IsEmpty
        );
    }

    public override async Task<WebSocketReceiveResult> ReceiveAsync(
        ArraySegment<byte> buffer,
        CancellationToken cancellationToken
    )
    {
        ValueWebSocketReceiveResult result = await ReceiveAsync(
            buffer.AsMemory(),
            cancellationToken
        );
        return new(result.Count, result.MessageType, result.EndOfMessage);
    }

    public override Task CloseOutputAsync(
        WebSocketCloseStatus closeStatus,
        string? statusDescription,
        CancellationToken cancellationToken
    )
    {
        ClosedWith = (closeStatus, statusDescription);
        if (_state == WebSocketState.CloseReceived)
        {
            _state = WebSocketState.Closed;
            return Task.CompletedTask;
        }

        _state = WebSocketState.CloseSent;
        if (!IgnoreClose)
        {
            CloseFromServer(closeStatus, statusDescription);
        }

        return Task.CompletedTask;
    }

    public override Task CloseAsync(
        WebSocketCloseStatus closeStatus,
        string? statusDescription,
        CancellationToken cancellationToken
    ) => CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

    public override void Abort()
    {
        _state = WebSocketState.Aborted;
        _aborted.Cancel();
    }

    public override void Dispose()
    {
        IsDisposed = true;
        _aborted.Dispose();
    }
}
