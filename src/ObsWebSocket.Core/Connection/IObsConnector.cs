using System.Net.WebSockets;

namespace ObsWebSocket.Core.Connection;

/// <summary>Opens the WebSocket the client talks over.</summary>
/// <remarks>
/// Register your own for a proxy, a client certificate or a connection through something else than a network socket.
/// </remarks>
public interface IObsConnector
{
    /// <summary>Opens a connection.</summary>
    /// <param name="serverUri">The address of OBS.</param>
    /// <param name="subProtocol">The WebSocket subprotocol to ask for. It decides the format OBS answers in.</param>
    /// <param name="cancellationToken">Cancels the attempt.</param>
    /// <returns>The open WebSocket, which the client disposes.</returns>
    Task<WebSocket> ConnectAsync(
        Uri serverUri,
        string subProtocol,
        CancellationToken cancellationToken
    );
}
