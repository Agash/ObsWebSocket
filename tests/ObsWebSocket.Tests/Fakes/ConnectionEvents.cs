using System.Globalization;
using System.Threading.Channels;
using ObsWebSocket.Core;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>Records the connection events of a client as short texts, in order.</summary>
internal sealed class ConnectionEvents
{
    private readonly Channel<string> _unread = Channel.CreateUnbounded<string>();
    private readonly List<string> _all = [];

    public ConnectionEvents(ObsWebSocketClient client)
    {
        client.Connecting += (_, e) => Add("connecting", e.AttemptNumber);
        client.Connected += (_, _) => Add("connected");
        client.ConnectionFailed += (_, e) => Add("failed", e.AttemptNumber);
        client.AuthenticationFailure += (_, e) => Add("refused", e.AttemptNumber);
        client.Disconnected += (_, e) =>
        {
            LastReason = e.ReasonException;
            Add(e.WillReconnect ? "lost" : "disconnected");
        };
    }

    public Exception? LastReason { get; private set; }

    public string All
    {
        get
        {
            lock (_all)
            {
                return string.Join(", ", _all);
            }
        }
    }

    /// <summary>Waits for the next event with this text; the ones before it count as seen.</summary>
    public async Task WaitForAsync(string text, CancellationToken cancellationToken)
    {
        string seen;
        do
        {
            seen = await _unread.Reader.ReadAsync(cancellationToken);
        } while (seen != text);
    }

    private void Add(string what, int attempt) =>
        Add(string.Create(CultureInfo.InvariantCulture, $"{what} {attempt}"));

    private void Add(string text)
    {
        lock (_all)
        {
            _all.Add(text);
        }

        _ = _unread.Writer.TryWrite(text);
    }
}
