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
    private static readonly ObsWebSocketClientOptionsValidator _validator = new();

    private ObsConnectionSettings(Uri serverUri, ObsWebSocketClientOptions options)
    {
        ServerUri = serverUri;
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

    /// <summary>Gets the address of OBS.</summary>
    public Uri ServerUri { get; }

    /// <summary>Gets the password for the handshake.</summary>
    public string? Password { get; }

    /// <summary>Gets the format the connection is opened with.</summary>
    public SerializationFormat Format { get; }

    /// <summary>Gets the events to ask for when identifying.</summary>
    public EventSubscription EventSubscriptions { get; }

    /// <summary>Gets how long each step of the handshake may take.</summary>
    public TimeSpan HandshakeTimeout { get; }

    public int MaxIncomingMessageBytes { get; }

    /// <summary>Gets a value indicating whether a lost connection is retried.</summary>
    public bool AutoReconnectEnabled { get; }

    /// <summary>Gets the number of attempts; a negative one means without end.</summary>
    public int MaxReconnectAttempts { get; }

    /// <summary>Gets the wait before the first retry.</summary>
    public TimeSpan InitialReconnectDelay { get; }

    /// <summary>Gets the longest wait.</summary>
    public TimeSpan MaxReconnectDelay { get; }

    /// <summary>Gets the factor each wait grows by, never below 1.</summary>
    public double ReconnectBackoffMultiplier { get; }

    /// <summary>
    /// Captures the values a connection is built from.
    /// </summary>
    /// <param name="options">The options to read, normally the current monitored value.</param>
    /// <returns>An immutable snapshot.</returns>
    /// <exception cref="OptionsValidationException">The options are not valid.</exception>
    public static ObsConnectionSettings Capture(ObsWebSocketClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptionsResult result = _validator.Validate(name: null, options);
        if (result.Failed || options.ServerUri is not { } serverUri)
        {
            throw new OptionsValidationException(
                Options.DefaultName,
                typeof(ObsWebSocketClientOptions),
                result.Failures ?? []
            );
        }

        return new ObsConnectionSettings(serverUri, options);
    }
}
