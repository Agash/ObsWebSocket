namespace ObsWebSocket.Core;

/// <summary>
/// There is no connection to OBS, or it ended before the answer arrived. The inner exception says why, unless the client
/// disconnected itself.
/// </summary>
public sealed class ObsWebSocketNotConnectedException : ObsWebSocketException
{
    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketNotConnectedException"/> class.</summary>
    public ObsWebSocketNotConnectedException()
        : this("The client is not connected to OBS.") { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketNotConnectedException"/> class.</summary>
    /// <param name="message">What was not possible.</param>
    public ObsWebSocketNotConnectedException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketNotConnectedException"/> class.</summary>
    /// <param name="message">What was not possible.</param>
    /// <param name="innerException">Why the connection ended.</param>
    public ObsWebSocketNotConnectedException(string message, Exception? innerException)
        : base(message, innerException) { }
}
