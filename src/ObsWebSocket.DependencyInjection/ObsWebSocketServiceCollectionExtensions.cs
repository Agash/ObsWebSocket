using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Connection;

namespace ObsWebSocket.DependencyInjection;

/// <summary>Registers clients in an <see cref="IServiceCollection"/>.</summary>
public static class ObsWebSocketServiceCollectionExtensions
{
    /// <summary>Adds one <see cref="ObsWebSocketClient"/> for the whole application.</summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="configure">Sets the options.</param>
    /// <returns>A builder for this client.</returns>
    /// <remarks>
    /// The client uses a registered <see cref="IObsConnector"/>, <see cref="IObsReconnectDelays"/> and
    /// <see cref="TimeProvider"/>. Changed options apply without a restart.
    /// </remarks>
    public static IObsWebSocketClientBuilder AddObsWebSocketClient(
        this IServiceCollection services,
        Action<ObsWebSocketClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        AddOptions(services, Options.DefaultName, configure);
        services.TryAddSingleton(static provider => Create(provider, name: null));
        return new ObsWebSocketClientBuilder(services, Name: null);
    }

    /// <summary>
    /// Adds a client under a name, for applications that talk to more than one OBS. Resolve it with
    /// <c>[FromKeyedServices(name)]</c>.
    /// </summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="name">The name of the client and of its options.</param>
    /// <param name="configure">Sets the options.</param>
    /// <returns>A builder for this client.</returns>
    /// <remarks>
    /// An <see cref="IObsConnector"/> or <see cref="IObsReconnectDelays"/> registered under the same name is used by
    /// this client only.
    /// </remarks>
    public static IObsWebSocketClientBuilder AddObsWebSocketClient(
        this IServiceCollection services,
        string name,
        Action<ObsWebSocketClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(name);
        AddOptions(services, name, configure);
        services.TryAddKeyedSingleton(name, (provider, _) => Create(provider, name));
        return new ObsWebSocketClientBuilder(services, name);
    }

    private static void AddOptions(
        IServiceCollection services,
        string name,
        Action<ObsWebSocketClientOptions>? configure
    )
    {
        _ = services.AddMetrics();
        services.TryAddSingleton(static provider => new ObsWebSocketMetrics(
            provider.GetRequiredService<IMeterFactory>()
        ));
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<
                IValidateOptions<ObsWebSocketClientOptions>,
                ObsWebSocketClientOptionsValidator
            >()
        );
        OptionsBuilder<ObsWebSocketClientOptions> options =
            services.AddOptions<ObsWebSocketClientOptions>(name);
        if (configure is not null)
        {
            _ = options.Configure(configure);
        }
    }

    private static ObsWebSocketClient Create(IServiceProvider services, string? name)
    {
        ILogger<ObsWebSocketClient>? logger = services.GetService<ILogger<ObsWebSocketClient>>();
        MonitoredClientOptions options = new(
            services.GetRequiredService<IOptionsMonitor<ObsWebSocketClientOptions>>(),
            logger ?? NullLogger<ObsWebSocketClient>.Instance,
            name ?? Options.DefaultName
        );

        // A mistake in the options shows when the client is resolved, before the first connect.
        _ = options.Value;

        return new ObsWebSocketClient(
            options,
            logger,
            Find<IObsConnector>(services, name),
            services.GetService<TimeProvider>(),
            services.GetRequiredService<ObsWebSocketMetrics>(),
            services.GetKeyedService<RequestPipeline>(name)?.Value,
            Find<IObsReconnectDelays>(services, name)
        );
    }

    /// <summary>Finds the service registered for one client, or else for all of them.</summary>
    private static T? Find<T>(IServiceProvider services, string? name)
        where T : class =>
        (name is null ? null : services.GetKeyedService<T>(name)) ?? services.GetService<T>();
}
