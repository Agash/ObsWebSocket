using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ObsWebSocket.Core;

/// <summary>
/// Presents one client's current monitored options as <see cref="IOptions{T}"/>.
/// </summary>
/// <remarks>
/// The monitor throws on every read after a change that does not validate. The last valid options stay in use then, so
/// a mistake in a settings file does not fail the requests of a working connection.
/// </remarks>
/// <param name="monitor">The monitor to read from.</param>
/// <param name="logger">The logger a refused change is reported to.</param>
/// <param name="name">The client's key, or <see langword="null"/> for the unnamed client.</param>
internal sealed class MonitorBackedOptions(
    IOptionsMonitor<ObsWebSocketClientOptions> monitor,
    ILogger logger,
    string? name
) : IOptions<ObsWebSocketClientOptions>
{
    private ObsWebSocketClientOptions? _lastValid;
    private string? _reported;

    /// <inheritdoc/>
    /// <exception cref="OptionsValidationException">The options have never been valid.</exception>
    public ObsWebSocketClientOptions Value
    {
        get
        {
            try
            {
                ObsWebSocketClientOptions current = monitor.Get(name ?? Options.DefaultName);
                _lastValid = current;
                _reported = null;
                return current;
            }
            catch (OptionsValidationException exception) when (_lastValid is { } lastValid)
            {
                if (!string.Equals(_reported, exception.Message, StringComparison.Ordinal))
                {
                    _reported = exception.Message;
                    logger.LogInvalidOptionsIgnored(exception);
                }

                return lastValid;
            }
        }
    }
}
