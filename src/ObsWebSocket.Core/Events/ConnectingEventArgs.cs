namespace ObsWebSocket.Core.Events;

/// <summary>
/// Provides data for the <see cref="ObsWebSocketClient.Connecting"/> event.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="ConnectingEventArgs"/> class.
/// </remarks>
/// <param name="serverUri">The URI the client is attempting to connect to.</param>
/// <param name="attemptNumber">The current connection attempt number.</param>
public sealed class ConnectingEventArgs(Uri serverUri, int attemptNumber) : EventArgs
{
    /// <summary>
    /// Gets the URI the client is attempting to connect to.
    /// </summary>
    public Uri ServerUri { get; } = serverUri;

    /// <summary>
    /// Gets the current connection attempt number (1 for the initial attempt).
    /// </summary>
    public int AttemptNumber { get; } = attemptNumber;
}
