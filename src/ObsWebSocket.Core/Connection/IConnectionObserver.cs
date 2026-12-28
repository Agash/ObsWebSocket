using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Connection;

/// <summary>Is told what happens to the connection. Implementations do not throw.</summary>
internal interface IConnectionObserver
{
    void OnConnecting(Uri serverUri, int attempt);

    void OnConnected();

    void OnAttemptFailed(Uri serverUri, int attempt, Exception failure);

    void OnAuthenticationFailed(Uri serverUri, int attempt, Exception failure);

    void OnDisconnected(ConnectionLoop loop, Exception? reason, bool willReconnect);

    void OnEvent(EventMessage message);
}
