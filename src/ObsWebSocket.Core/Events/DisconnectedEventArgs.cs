namespace ObsWebSocket.Core.Events;

/// <summary>
/// Provides data for the <see cref="ObsWebSocketClient.Disconnected"/> event.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="DisconnectedEventArgs"/> class.
/// </remarks>
/// <param name="reasonException">The exception that caused the disconnection, or <see langword="null"/> for a graceful disconnection.</param>
/// <param name="willReconnect">Whether the client is about to connect again.</param>
public sealed class DisconnectedEventArgs(Exception? reasonException, bool willReconnect)
    : EventArgs
{
    /// <summary>
    /// Gets the exception that caused the disconnection, or <see langword="null"/> if disconnected gracefully via <see cref="ObsWebSocketClient.DisconnectAsync"/>.
    /// </summary>
    public Exception? ReasonException { get; } = reasonException;

    /// <summary>Gets a value indicating whether the client is about to connect again.</summary>
    public bool WillReconnect { get; } = willReconnect;
}
