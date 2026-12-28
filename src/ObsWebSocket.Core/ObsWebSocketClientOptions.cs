using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core;

/// <summary>
/// Options for configuring the <see cref="ObsWebSocketClient"/>.
/// </summary>
public sealed class ObsWebSocketClientOptions
{
    /// <summary>
    /// The URI of the OBS WebSocket server (e.g., ws://localhost:4455).
    /// This must be provided either directly or via configuration.
    /// </summary>
    public Uri? ServerUri { get; set; }

    /// <summary>
    /// The password for authentication, if required by the server.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Optional event subscriptions. Defaults to all non-high-volume events when null.
    /// </summary>
    public EventSubscription? EventSubscriptions { get; set; }

    /// <summary>Gets or sets how long each step of connecting may take. By default 5 seconds.</summary>
    public TimeSpan HandshakeTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Gets or sets how long to wait for the answer to a request. By default 10 seconds.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Specifies the serialization format (JSON or MessagePack) to use for communication.
    /// Defaults to <see cref="SerializationFormat.Json"/>.
    /// </summary>
    public SerializationFormat Format { get; set; } = SerializationFormat.Json;

    /// <summary>
    /// Gets or sets whether the client should automatically attempt to reconnect if the connection is lost unexpectedly.
    /// Defaults to <c>true</c>.
    /// </summary>
    public bool AutoReconnectEnabled { get; set; } = true;

    /// <summary>Gets or sets the wait before the second attempt to connect. By default 5 seconds.</summary>
    public TimeSpan InitialReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets or sets the maximum number of consecutive reconnection attempts before giving up.
    /// Set to 0 to disable retries even if <see cref="AutoReconnectEnabled"/> is true.
    /// Set to a negative value (e.g., -1) for infinite retry attempts.
    /// Defaults to 5 attempts.
    /// </summary>
    public int MaxReconnectAttempts { get; set; } = 5;

    /// <summary>
    /// Gets or sets the multiplier applied to the reconnect delay for exponential backoff.
    /// A value of 1.0 means fixed delay. Must be >= 1.0.
    /// Defaults to 2.0.
    /// </summary>
    public double ReconnectBackoffMultiplier { get; set; } = 2.0;

    /// <summary>Gets or sets the longest wait between two attempts. By default one minute.</summary>
    public TimeSpan MaxReconnectDelay { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Retries requests OBS refuses with <c>NotReady</c> (207), which it does while changing
    /// scene collection or shutting down. Off by default.
    /// </summary>
    public NotReadyRetryOptions NotReadyRetry { get; set; } = new();

    /// <summary>
    /// Gets or sets the largest inbound message the client will assemble, in bytes.
    /// Defaults to 64 MiB.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The size of a WebSocket message is only known at its end. The client stops at this limit and the connection ends
    /// with <see cref="ObsWebSocketMessageTooLargeException"/>.
    /// </para>
    /// <para>
    /// The default is generous because legitimate responses are large: a
    /// <c>GetSourceScreenshot</c> of a 4K canvas is a base64 data URI of several megabytes, and a
    /// big scene collection's item list is not small either. Size it to the largest response the
    /// application asks OBS for.
    /// </para>
    /// </remarks>
    public int MaxIncomingMessageBytes { get; set; } = 64 * 1024 * 1024;
}
