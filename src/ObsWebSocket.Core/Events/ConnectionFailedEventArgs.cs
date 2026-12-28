namespace ObsWebSocket.Core.Events;

/// <summary>
/// Provides data for the <see cref="ObsWebSocketClient.ConnectionFailed"/> event.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="ConnectionFailedEventArgs"/> class.
/// </remarks>
/// <param name="serverUri">The URI the client attempted to connect to.</param>
/// <param name="attemptNumber">The connection attempt number that failed.</param>
/// <param name="errorException">The exception that occurred.</param>
public sealed class ConnectionFailedEventArgs(
    Uri serverUri,
    int attemptNumber,
    Exception errorException
) : EventArgs
{
    /// <summary>
    /// Gets the URI the client attempted to connect to.
    /// </summary>
    public Uri ServerUri { get; } = serverUri;

    /// <summary>
    /// Gets the connection attempt number that failed.
    /// </summary>
    public int AttemptNumber { get; } = attemptNumber;

    /// <summary>
    /// Gets the exception that occurred during the connection attempt.
    /// </summary>
    public Exception ErrorException { get; } = errorException;
}
