using ObsWebSocket.Core.Connection;

namespace ObsWebSocket.Core;

/// <summary>Waits that grow with each failed attempt, spread so that many clients do not return together.</summary>
internal sealed class ReconnectDelays(ObsConnectionSettings settings) : IObsReconnectDelays
{
    public ValueTask<TimeSpan> GetDelayAsync(
        int retryIndex,
        CancellationToken cancellationToken = default
    )
    {
        double grown =
            settings.InitialReconnectDelay.TotalMilliseconds
            * Math.Pow(settings.ReconnectBackoffMultiplier, Math.Max(retryIndex, 0));
        double spread = 0.75 + (Random.Shared.NextDouble() * 0.5);
        return ValueTask.FromResult(
            TimeSpan.FromMilliseconds(
                Math.Min(grown, settings.MaxReconnectDelay.TotalMilliseconds) * spread
            )
        );
    }
}
