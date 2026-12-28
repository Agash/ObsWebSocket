using Microsoft.Extensions.Options;

namespace ObsWebSocket.Core;

/// <summary>
/// Validates <see cref="ObsWebSocketClientOptions"/>. The client does so itself before it connects.
/// </summary>
/// <remarks>
/// Written out rather than using DataAnnotations, which reflects over the options type and is
/// not trim or Native AOT safe.
/// </remarks>
public sealed class ObsWebSocketClientOptionsValidator : IValidateOptions<ObsWebSocketClientOptions>
{
    /// <inheritdoc/>
    public ValidateOptionsResult Validate(string? name, ObsWebSocketClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (options.ServerUri is null)
        {
            failures.Add("ServerUri is required, for example ws://localhost:4455.");
        }
        else if (options.ServerUri.Scheme is not ("ws" or "wss"))
        {
            failures.Add(
                $"ServerUri scheme must be ws or wss, but was '{options.ServerUri.Scheme}'."
            );
        }

        if (options.HandshakeTimeout <= TimeSpan.Zero)
        {
            failures.Add("HandshakeTimeout must be greater than zero.");
        }

        if (options.RequestTimeout <= TimeSpan.Zero)
        {
            failures.Add("RequestTimeout must be greater than zero.");
        }

        if (options.InitialReconnectDelay < TimeSpan.Zero)
        {
            failures.Add("InitialReconnectDelay cannot be negative.");
        }

        if (options.MaxReconnectDelay < options.InitialReconnectDelay)
        {
            failures.Add("MaxReconnectDelay cannot be less than InitialReconnectDelay.");
        }

        if (options.ReconnectBackoffMultiplier < 1.0)
        {
            failures.Add("ReconnectBackoffMultiplier must be at least 1.0.");
        }

        // Rejected here rather than clamped at the receive loop, so a limit too small to carry a
        // real response is reported as misconfiguration instead of as a connection that keeps
        // dying on the first screenshot.
        if (options.MaxIncomingMessageBytes <= 0)
        {
            failures.Add("MaxIncomingMessageBytes must be greater than zero.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
