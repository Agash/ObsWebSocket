using System.Globalization;

namespace ObsWebSocket.Core;

/// <summary>
/// Thrown when an inbound message exceeds
/// <see cref="ObsWebSocketClientOptions.MaxIncomingMessageBytes"/>.
/// </summary>
/// <remarks>
/// Ends the connection rather than the single message. By the time the limit is reached the
/// remaining fragments of that message cannot be skipped without also losing track of where the
/// next message begins, and a peer that sends one is not one to keep reading from.
/// </remarks>
public sealed class ObsWebSocketMessageTooLargeException : ObsWebSocketException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ObsWebSocketMessageTooLargeException"/> class for a message that
    /// crossed the limit.
    /// </summary>
    /// <param name="maxBytes">The configured ceiling.</param>
    /// <param name="attemptedBytes">The size the message had reached when it was stopped.</param>
    public ObsWebSocketMessageTooLargeException(int maxBytes, long attemptedBytes)
        : base(
            string.Create(
                CultureInfo.InvariantCulture,
                $"A message reached {attemptedBytes} bytes, more than the {maxBytes} allowed by {nameof(ObsWebSocketClientOptions)}.{nameof(ObsWebSocketClientOptions.MaxIncomingMessageBytes)}. Raise the limit if OBS really sends messages this large."
            )
        )
    {
        MaxBytes = maxBytes;
        AttemptedBytes = attemptedBytes;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObsWebSocketMessageTooLargeException"/> class with a message.
    /// </summary>
    /// <param name="message">The message describing the failure.</param>
    public ObsWebSocketMessageTooLargeException(string message)
        : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ObsWebSocketMessageTooLargeException"/> class with a message and
    /// inner exception.
    /// </summary>
    /// <param name="message">The message describing the failure.</param>
    /// <param name="innerException">The underlying cause.</param>
    public ObsWebSocketMessageTooLargeException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketMessageTooLargeException"/> class.</summary>
    public ObsWebSocketMessageTooLargeException()
        : base("An incoming message exceeded the configured size limit.") { }

    /// <summary>Gets the limit from the options, in bytes.</summary>
    public int MaxBytes { get; }

    /// <summary>Gets the size the message had reached, in bytes.</summary>
    public long AttemptedBytes { get; }
}
