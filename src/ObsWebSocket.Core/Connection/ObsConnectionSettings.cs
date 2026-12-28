using Microsoft.Extensions.Options;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Connection;

/// <summary>
/// The options that are fixed for the life of one connection, captured when it is established.
/// </summary>
/// <remarks>
/// The sub-protocol is agreed during the handshake, so endpoint, credentials, format and
/// subscriptions cannot change underneath a live connection. Everything else stays on the options
/// monitor and is read per call.
/// </remarks>
internal sealed class ObsConnectionSettings
{
    private static readonly ObsWebSocketClientOptionsValidator s_validator = new();

    private ObsConnectionSettings(ObsWebSocketClientOptions options)
    {
        ServerUri = options.ServerUri!;
        Password = options.Password;
        Format = options.Format;
        EventSubscriptions = options.EventSubscriptions ?? EventSubscription.All;
        HandshakeTimeout = options.HandshakeTimeout;
        MaxIncomingMessageBytes = options.MaxIncomingMessageBytes;
        AutoReconnectEnabled = options.AutoReconnectEnabled;
        MaxReconnectAttempts = options.MaxReconnectAttempts;
        InitialReconnectDelay = options.InitialReconnectDelay;
        MaxReconnectDelay = options.MaxReconnectDelay;
        ReconnectBackoffMultiplier = options.ReconnectBackoffMultiplier;
    }

    /// <summary>Where this connection was established to.</summary>
    public Uri ServerUri { get; }

    /// <summary>The password presented during this connection's handshake.</summary>
    public string? Password { get; }

    /// <summary>The wire format this connection negotiated.</summary>
    public SerializationFormat Format { get; }

    /// <summary>The subscriptions requested when identifying.</summary>
    public EventSubscription EventSubscriptions { get; }

    /// <summary>Timeout for the Hello/Identified exchange.</summary>
    public TimeSpan HandshakeTimeout { get; }

    public int MaxIncomingMessageBytes { get; }

    /// <summary>Whether a lost connection is retried.</summary>
    public bool AutoReconnectEnabled { get; }

    /// <summary>Retry ceiling; negative means unlimited.</summary>
    public int MaxReconnectAttempts { get; }

    /// <summary>Delay before the first retry.</summary>
    public TimeSpan InitialReconnectDelay { get; }

    /// <summary>Ceiling on the backoff delay.</summary>
    public TimeSpan MaxReconnectDelay { get; }

    /// <summary>Backoff growth per attempt, never below 1.0.</summary>
    public double ReconnectBackoffMultiplier { get; }

    /// <summary>
    /// Captures the values a connection is built from.
    /// </summary>
    /// <param name="options">The options to read, normally the current monitored value.</param>
    /// <returns>An immutable snapshot.</returns>
    /// <exception cref="ArgumentNullException">Thrown if no server URI is configured.</exception>
    public static ObsConnectionSettings Capture(ObsWebSocketClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptionsResult result = s_validator.Validate(name: null, options);
        if (result.Failed)
        {
            throw new OptionsValidationException(
                Options.DefaultName,
                typeof(ObsWebSocketClientOptions),
                result.Failures
            );
        }

        return new ObsConnectionSettings(options);
    }

    /// <summary>
    /// Reports whether a configuration change requires a new connection.
    /// </summary>
    /// <remarks>Only the values the socket is built from count.</remarks>
    /// <param name="other">The updated settings.</param>
    /// <returns><see langword="true"/> when the live connection no longer matches.</returns>
    public bool RequiresNewConnection(ObsConnectionSettings other) =>
        ServerUri != other.ServerUri
        || !string.Equals(Password, other.Password, StringComparison.Ordinal)
        || Format != other.Format
        || EventSubscriptions != other.EventSubscriptions;
}
