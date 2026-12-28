namespace ObsWebSocket.Core.Events;

/// <summary>
/// Provides data for the <see cref="ObsWebSocketClient.AuthenticationFailure"/> event.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="AuthenticationFailureEventArgs"/> class.
/// </remarks>
/// <param name="serverUri">The URI the client attempted to connect to.</param>
/// <param name="attemptNumber">The connection attempt number that failed authentication.</param>
/// <param name="errorException">The exception indicating the failure.</param>
public sealed class AuthenticationFailureEventArgs(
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
    /// Gets the connection attempt number during which authentication failed.
    /// </summary>
    public int AttemptNumber { get; } = attemptNumber;

    /// <summary>
    /// Gets the exception indicating the authentication failure.
    /// </summary>
    public Exception ErrorException { get; } = errorException;
}
