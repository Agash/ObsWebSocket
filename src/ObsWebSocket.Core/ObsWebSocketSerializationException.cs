namespace ObsWebSocket.Core;

/// <summary>
/// Thrown when a payload cannot be serialized for sending or deserialized on receipt.
/// </summary>
public class ObsWebSocketSerializationException : ObsWebSocketException
{
    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketSerializationException"/> class.</summary>
    public ObsWebSocketSerializationException() { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketSerializationException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public ObsWebSocketSerializationException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketSerializationException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying cause.</param>
    public ObsWebSocketSerializationException(string message, Exception innerException)
        : base(message, innerException) { }
}
