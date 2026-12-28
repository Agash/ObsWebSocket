using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ObsWebSocket.Core;

/// <summary>
/// Reports whether the client is connected to OBS.
/// </summary>
/// <param name="client">The client to report on.</param>
internal sealed class ObsWebSocketHealthCheck(ObsWebSocketClient client) : IHealthCheck
{
    /// <inheritdoc/>
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    ) =>
        Task.FromResult(
            client.IsConnected
                ? HealthCheckResult.Healthy("Connected to OBS.")
                : HealthCheckResult.Unhealthy("Not connected to OBS.")
        );
}

/// <summary>
/// Host integration for the client.
/// </summary>
public static class ObsWebSocketHostingExtensions
{
    /// <summary>
    /// Adds the client, taking its endpoint from a connection string.
    /// </summary>
    /// <remarks>
    /// Reads <c>ConnectionStrings:{name}</c>, so the endpoint is configured the same way as any
    /// other resource an application connects to. A password may be supplied in the connection
    /// string as a <c>password</c> query parameter, or set on the options.
    /// </remarks>
    /// <param name="builder">The host application builder.</param>
    /// <param name="connectionName">The connection string name, also the key for the client.</param>
    /// <param name="configureOptions">An optional action to configure the remaining options.</param>
    /// <returns>A builder for configuring this client.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the connection string is missing.</exception>
    public static IObsWebSocketClientBuilder AddObsWebSocketClient(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<ObsWebSocketClientOptions>? configureOptions = null
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(connectionName);

        string connectionString = builder.Configuration.GetConnectionString(connectionName)
            ?? throw new InvalidOperationException(
                $"No connection string named '{connectionName}' was found. Add ConnectionStrings:{connectionName}, for example ws://localhost:4455."
            );

        return builder.Services.AddObsWebSocketClient(options =>
        {
            ApplyConnectionString(options, connectionString);
            configureOptions?.Invoke(options);
        });
    }

    /// <summary>
    /// Reads an endpoint, and optionally a password, out of a connection string.
    /// </summary>
    /// <param name="options">The options to populate.</param>
    /// <param name="connectionString">The connection string to read.</param>
    internal static void ApplyConnectionString(
        ObsWebSocketClientOptions options,
        string connectionString
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrEmpty(connectionString);

        Uri uri = new(connectionString, UriKind.Absolute);

        if (!string.IsNullOrEmpty(uri.Query))
        {
            foreach (string pair in uri.Query.TrimStart('?').Split('&'))
            {
                string[] parts = pair.Split('=', 2);
                if (
                    parts.Length == 2
                    && parts[0].Equals("password", StringComparison.OrdinalIgnoreCase)
                )
                {
                    options.Password = Uri.UnescapeDataString(parts[1]);
                }
            }
        }

        options.ServerUri = new UriBuilder(uri) { Query = string.Empty }.Uri;
    }

    /// <summary>
    /// Adds a health check reporting whether the client is connected.
    /// </summary>
    /// <param name="builder">The health checks builder.</param>
    /// <param name="name">The name to register the check under.</param>
    /// <param name="failureStatus">Status to report when not connected.</param>
    /// <param name="tags">Tags for filtering checks.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHealthChecksBuilder AddObsWebSocket(
        this IHealthChecksBuilder builder,
        string name = "obs-websocket",
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddCheck<ObsWebSocketHealthCheck>(name, failureStatus, tags ?? []);
    }
}
