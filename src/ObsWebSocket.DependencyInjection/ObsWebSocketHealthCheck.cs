using Microsoft.Extensions.Diagnostics.HealthChecks;
using ObsWebSocket.Core;

namespace ObsWebSocket.DependencyInjection;

/// <summary>Reports whether a client is connected to OBS.</summary>
internal sealed class ObsWebSocketHealthCheck(ObsWebSocketClient client) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            client.IsConnected
                ? HealthCheckResult.Healthy("Connected to OBS.")
                : new HealthCheckResult(context.Registration.FailureStatus, "Not connected to OBS.")
        );
}
