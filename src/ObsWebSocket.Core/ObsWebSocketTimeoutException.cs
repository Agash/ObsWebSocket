namespace ObsWebSocket.Core;

/// <summary>
/// Thrown when a request or an awaited event does not complete within its timeout.
/// </summary>
public class ObsWebSocketTimeoutException : ObsWebSocketException
{
    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketTimeoutException"/> class.</summary>
    public ObsWebSocketTimeoutException() { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketTimeoutException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public ObsWebSocketTimeoutException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketTimeoutException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying cause.</param>
    public ObsWebSocketTimeoutException(string message, Exception innerException)
        : base(message, innerException) { }
}
