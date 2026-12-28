using System.Net.WebSockets;

namespace ObsWebSocket.Core.Connection;

/// <summary>Connects over the network.</summary>
internal sealed class ClientWebSocketConnector : IObsConnector
{
    // A computer that goes to sleep or loses its network closes nothing. The pings find that out.
    private static readonly TimeSpan s_pingInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan s_pongTimeout = TimeSpan.FromSeconds(30);

    public async Task<WebSocket> ConnectAsync(
        Uri serverUri,
        string subProtocol,
        CancellationToken cancellationToken
    )
    {
        ClientWebSocket socket = new();
        try
        {
            socket.Options.AddSubProtocol(subProtocol);
            socket.Options.KeepAliveInterval = s_pingInterval;
            socket.Options.KeepAliveTimeout = s_pongTimeout;
            await socket.ConnectAsync(serverUri, cancellationToken).ConfigureAwait(false);
            return socket;
        }
        catch
        {
            // Deliberately not logged: the caller gets the exception.
            socket.Dispose();
            throw;
        }
    }
}
