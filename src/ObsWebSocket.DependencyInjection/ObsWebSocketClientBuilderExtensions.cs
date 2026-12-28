using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;
using Polly;

namespace ObsWebSocket.DependencyInjection;

/// <summary>What a registered client can do beyond being resolved.</summary>
public static class ObsWebSocketClientBuilderExtensions
{
    extension(IObsWebSocketClientBuilder builder)
    {
        /// <summary>Connects when the host starts, and disconnects when it stops.</summary>
        /// <returns>The same builder.</returns>
        /// <remarks>
        /// The host does not wait for OBS. When the options the connection was made with change, the client connects
        /// anew.
        /// </remarks>
        public IObsWebSocketClientBuilder WithAutoConnect()
        {
            ArgumentNullException.ThrowIfNull(builder);
            string? name = builder.Name;
            _ = builder.Services.AddSingleton<IHostedService>(
                provider => new ObsWebSocketConnectionService(
                    Resolve(provider, name),
                    provider.GetRequiredService<IOptionsMonitor<ObsWebSocketClientOptions>>(),
                    provider.GetRequiredService<ILogger<ObsWebSocketConnectionService>>(),
                    name ?? Options.DefaultName
                )
            );
            return builder;
        }

        /// <summary>Adds a health check that reports whether the client is connected.</summary>
        /// <param name="name">
        /// The name of the check. By default <c>obs-websocket</c>, followed by the name of the client if it has one.
        /// </param>
        /// <param name="failureStatus">What to report without a connection. By default unhealthy.</param>
        /// <param name="tags">Tags to select checks with.</param>
        /// <returns>The same builder.</returns>
        public IObsWebSocketClientBuilder WithHealthCheck(
            string? name = null,
            HealthStatus? failureStatus = null,
            IEnumerable<string>? tags = null
        )
        {
            ArgumentNullException.ThrowIfNull(builder);
            string? client = builder.Name;
            _ = builder
                .Services.AddHealthChecks()
                .Add(
                    new HealthCheckRegistration(
                        name ?? (client is null ? "obs-websocket" : $"obs-websocket-{client}"),
                        provider => new ObsWebSocketHealthCheck(Resolve(provider, client)),
                        failureStatus,
                        tags
                    )
                );
            return builder;
        }

        /// <summary>Sends the requests of this client through a pipeline of your own.</summary>
        /// <param name="create">Creates the pipeline, when the client is resolved.</param>
        /// <returns>The same builder.</returns>
        /// <remarks>
        /// It takes the place of the retry that <see cref="ObsWebSocketClientOptions.NotReadyRetry"/> describes. Add
        /// <see cref="ObsWebSocketResilience.CreateNotReadyRetry"/> to it to keep that.
        /// </remarks>
        public IObsWebSocketClientBuilder WithRequestPipeline(
            Func<IServiceProvider, ResiliencePipeline> create
        )
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(create);
            _ = builder.Services.AddKeyedSingleton(builder.Name, (provider, _) =>
                new RequestPipeline(create(provider))
            );
            return builder;
        }

        /// <summary>Sets options of this client.</summary>
        /// <param name="configure">Sets the options.</param>
        /// <returns>The same builder.</returns>
        public IObsWebSocketClientBuilder Configure(Action<ObsWebSocketClientOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configure);
            _ = builder.Services.Configure(builder.Name ?? Options.DefaultName, configure);
            return builder;
        }
    }

    private static ObsWebSocketClient Resolve(IServiceProvider services, string? name) =>
        services.GetRequiredKeyedService<ObsWebSocketClient>(name);
}
