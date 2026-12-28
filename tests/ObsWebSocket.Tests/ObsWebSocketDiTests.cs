using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.DependencyInjection;

namespace ObsWebSocket.Tests;

/// <summary>
/// Contains unit tests specifically for the dependency injection setup
/// provided by <see cref="ObsWebSocketServiceCollectionExtensions"/>.
/// </summary>
[TestClass]
public class ObsWebSocketDiTests
{
    /// <summary>
    /// Creates a basic ServiceCollection with minimal required services (logging).
    /// </summary>
    private static ServiceCollection CreateServiceCollectionWithLogging()
    {
        ServiceCollection services = new();
        // Add minimal logging provider (NullLogger) for tests not verifying log output
        _ = services.AddSingleton<ILoggerFactory, NullLoggerFactory>();
        _ = services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        return services;
    }

    /// <summary>
    /// Verifies that AddObsWebSocketClient registers all necessary services
    /// with the correct lifetimes (Singleton).
    /// </summary>
    [TestMethod]
    public void AddObsWebSocketClient_Default_RegistersServices()
    {
        // Arrange
        ServiceCollection services = CreateServiceCollectionWithLogging();

        // Act
        _ = services.AddObsWebSocketClient(o => o.ServerUri = new Uri("ws://localhost:4455")); // Register the client and its dependencies
        ServiceProvider provider = services.BuildServiceProvider(); // Build the container

        // Assert
        // Verify core services are registered and resolvable
        Assert.IsNotNull(provider.GetService<ObsWebSocketClient>());
        Assert.IsNotNull(provider.GetService<IOptions<ObsWebSocketClientOptions>>());
        Assert.IsNotNull(provider.GetService<ILogger<ObsWebSocketClient>>()); // Verify logger is available

        // Verify singleton lifetimes by resolving multiple times
        ObsWebSocketClient? client1 = provider.GetService<ObsWebSocketClient>();
        ObsWebSocketClient? client2 = provider.GetService<ObsWebSocketClient>();
        Assert.AreSame(client1, client2, "ObsWebSocketClient should be a singleton.");
    }

    /// <summary>
    /// Verifies that configuring options via the AddObsWebSocketClient action correctly
    /// sets the values in the resolved ObsWebSocketClientOptions.
    /// </summary>
    [TestMethod]
    public void AddObsWebSocketClient_WithConfiguration_SetsOptions()
    {
        // Arrange
        ServiceCollection services = CreateServiceCollectionWithLogging();
        Uri testUri = new("ws://test-server:1234");
        const string testPassword = "test-password";
        const EventSubscription testSubs =
            EventSubscription.General | EventSubscription.Transitions; // Example: General | Transitions
        var testHandshakeTimeout = TimeSpan.FromSeconds(9);
        var testRequestTimeout = TimeSpan.FromSeconds(8);
        const bool testAutoReconnect = false;
        var testReconnectDelay = TimeSpan.FromSeconds(1);
        const int testMaxAttempts = 99;
        const double testBackoff = 1.5;
        var testMaxDelay = TimeSpan.FromSeconds(7);

        // Act
        // Configure all options via the action
        _ = services.AddObsWebSocketClient(options =>
        {
            options.ServerUri = testUri;
            options.Password = testPassword;
            options.EventSubscriptions = testSubs;
            options.HandshakeTimeout = testHandshakeTimeout;
            options.RequestTimeout = testRequestTimeout;
            options.Format = SerializationFormat.MsgPack; // Test non-default format
            options.AutoReconnectEnabled = testAutoReconnect;
            options.InitialReconnectDelay = testReconnectDelay;
            options.MaxReconnectAttempts = testMaxAttempts;
            options.ReconnectBackoffMultiplier = testBackoff;
            options.MaxReconnectDelay = testMaxDelay;
        });
        ServiceProvider provider = services.BuildServiceProvider();
        IOptions<ObsWebSocketClientOptions>? resolvedOptions = provider.GetService<
            IOptions<ObsWebSocketClientOptions>
        >();

        // Assert
        Assert.IsNotNull(resolvedOptions?.Value, "Options should be resolved.");
        ObsWebSocketClientOptions optionsValue = resolvedOptions.Value;
        Assert.AreEqual(testUri, optionsValue.ServerUri);
        Assert.AreEqual(testPassword, optionsValue.Password);
        Assert.AreEqual(testSubs, optionsValue.EventSubscriptions);
        Assert.AreEqual(testHandshakeTimeout, optionsValue.HandshakeTimeout);
        Assert.AreEqual(testRequestTimeout, optionsValue.RequestTimeout);
        Assert.AreEqual(SerializationFormat.MsgPack, optionsValue.Format);
        Assert.AreEqual(testAutoReconnect, optionsValue.AutoReconnectEnabled);
        Assert.AreEqual(testReconnectDelay, optionsValue.InitialReconnectDelay);
        Assert.AreEqual(testMaxAttempts, optionsValue.MaxReconnectAttempts);
        Assert.AreEqual(testBackoff, optionsValue.ReconnectBackoffMultiplier);
        Assert.AreEqual(testMaxDelay, optionsValue.MaxReconnectDelay);
    }

    /// <summary>
    /// Verifies that when no configuration action is provided, the resolved options
    /// contain the s_expectedFailNoRetryLog default values.
    /// </summary>
    [TestMethod]
    public void AddObsWebSocketClient_WithoutConfiguration_UsesDefaults()
    {
        // Arrange
        ServiceCollection services = CreateServiceCollectionWithLogging();

        // Act
        _ = services.AddObsWebSocketClient(o => o.ServerUri = new Uri("ws://localhost:4455")); // Call without configuration action
        ServiceProvider provider = services.BuildServiceProvider();
        IOptions<ObsWebSocketClientOptions>? resolvedOptions = provider.GetService<
            IOptions<ObsWebSocketClientOptions>
        >();

        // Assert
        Assert.IsNotNull(resolvedOptions?.Value);
        ObsWebSocketClientOptions optionsValue = resolvedOptions.Value;
        Assert.AreEqual(new Uri("ws://localhost:4455"), optionsValue.ServerUri);
        Assert.IsNull(optionsValue.Password, "Default Password should be null.");
        Assert.IsNull(
            optionsValue.EventSubscriptions,
            "Default EventSubscriptions should be null."
        );
        Assert.AreEqual(TimeSpan.FromSeconds(5), optionsValue.HandshakeTimeout);
        Assert.AreEqual(TimeSpan.FromSeconds(10), optionsValue.RequestTimeout);
        Assert.AreEqual(SerializationFormat.Json, optionsValue.Format); // Default format
        Assert.IsTrue(optionsValue.AutoReconnectEnabled); // Default auto-reconnect
        Assert.AreEqual(TimeSpan.FromSeconds(5), optionsValue.InitialReconnectDelay);
        Assert.AreEqual(5, optionsValue.MaxReconnectAttempts);
        Assert.AreEqual(2.0, optionsValue.ReconnectBackoffMultiplier);
        Assert.AreEqual(TimeSpan.FromMinutes(1), optionsValue.MaxReconnectDelay);
    }

    /// <summary>
    /// Verifies that omitting ServerUri fails when the client is resolved, rather than later
    /// when a connection is attempted.
    /// </summary>
    // No timeout: nothing here waits on anything, so a wall clock limit only fails the test when
    // the machine is busy.
    [TestMethod]
    public void Resolve_WithoutServerUri_FailsValidation()
    {
        ServiceCollection services = CreateServiceCollectionWithLogging();
        _ = services.AddObsWebSocketClient(opts =>
        {
            opts.Password = "abc";
        });
        using ServiceProvider provider = services.BuildServiceProvider();

        OptionsValidationException ex = Assert.ThrowsExactly<OptionsValidationException>(
            provider.GetRequiredService<ObsWebSocketClient>
        );

        Assert.Contains(
            f => f.Contains("ServerUri", StringComparison.Ordinal),
            ex.Failures,
            "validation should name the missing option"
        );
    }
}
