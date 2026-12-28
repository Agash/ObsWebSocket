using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;

namespace ObsWebSocket.DependencyInjection;

/// <summary>The current options of one client.</summary>
/// <remarks>
/// The monitor throws on every read after a change that does not validate. The last valid options stay in use then, so
/// a mistake in a settings file does not fail the requests of a working connection.
/// </remarks>
/// <param name="monitor">The monitor to read from.</param>
/// <param name="logger">The logger a refused change is reported to.</param>
/// <param name="name">The name of the options.</param>
internal sealed class MonitoredClientOptions(
    IOptionsMonitor<ObsWebSocketClientOptions> monitor,
    ILogger logger,
    string name
) : IOptions<ObsWebSocketClientOptions>
{
    private string? _reported;

    /// <inheritdoc/>
    /// <exception cref="OptionsValidationException">The options have never been valid.</exception>
    public ObsWebSocketClientOptions Value
    {
        get
        {
            try
            {
                ObsWebSocketClientOptions current = monitor.Get(name);
                Volatile.Write(ref field, current);
                Volatile.Write(ref _reported, value: null);
                return current;
            }
            catch (OptionsValidationException exception)
                when (Volatile.Read(ref field) is { } lastValid)
            {
                // Every request reads the options, and one report is enough.
                string? reported = Interlocked.Exchange(ref _reported, exception.Message);
                if (!string.Equals(reported, exception.Message, StringComparison.Ordinal))
                {
                    logger.LogInvalidOptionsIgnored(exception);
                }

                return lastValid;
            }
        }
    }
}
