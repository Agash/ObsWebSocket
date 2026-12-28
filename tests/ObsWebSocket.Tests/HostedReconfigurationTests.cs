using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Connection;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.DependencyInjection;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// The hosted connection following configuration: a change to what the socket is built from has
/// to reconnect, anything else must not, and shutdown has to leave nothing running.
/// </summary>
[TestClass]
public sealed class HostedReconfigurationTests(TestContext testContext)
{
    private const int TestTimeout = 30_000;

    private sealed class Harness : IAsyncDisposable
    {
        public required ServiceProvider Provider { get; init; }
        public required IConfigurationRoot Configuration { get; init; }
        public required FakeObsServer Server { get; init; }
        public required IHostedService Service { get; init; }
        public required ObsWebSocketClient Client { get; init; }

        public void Change(string key, string value)
        {
            Configuration[$"Obs:{key}"] = value;
            Configuration.Reload();
        }

        public async ValueTask DisposeAsync() => await Provider.DisposeAsync();
    }

    private static Harness Build(
        FakeObsServer server,
        string? name = null,
        RecordingLogs? logs = null
    )
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Obs:ServerUri"] = "ws://first:4455",
                    ["Obs:AutoReconnectEnabled"] = "false",
                    ["Obs:RequestTimeout"] = "00:00:05",
                }
            )
            .Build();

        ServiceCollection services = new();
        _ = services.AddLogging(builder =>
        {
            if (logs is not null)
            {
                _ = builder.AddProvider(logs);
            }
        });
        IObsWebSocketClientBuilder client = name is null
            ? services.AddObsWebSocketClient()
            : services.AddObsWebSocketClient(name);
        _ = services.Configure<ObsWebSocketClientOptions>(
            name ?? Options.DefaultName,
            configuration.GetSection("Obs")
        );
        _ = client.WithAutoConnect();
        _ = services.AddSingleton<IObsConnector>(server);

        ServiceProvider provider = services.BuildServiceProvider();
        return new Harness
        {
            Provider = provider,
            Configuration = configuration,
            Server = server,
            Service = provider.GetServices<IHostedService>().Single(),
            Client = name is null
                ? provider.GetRequiredService<ObsWebSocketClient>()
                : provider.GetRequiredKeyedService<ObsWebSocketClient>(name),
        };
    }

    private CancellationToken Cancellation => testContext.CancellationToken;

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Service_StartThenStop_ConnectsThenDisconnects()
    {
        await using Harness harness = Build(new FakeObsServer());
        ConnectionEvents events = new(harness.Client);

        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        await harness.Service.StopAsync(Cancellation);
        Assert.IsFalse(harness.Client.IsConnected);
        Assert.AreEqual("connecting 1, connected, disconnected", events.All);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task StartAsync_ObsDoesNotAnswer_HostStartsAnyway()
    {
        await using Harness harness = Build(new FakeObsServer { StaySilent = true });
        ConnectionEvents events = new(harness.Client);

        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connecting 1", Cancellation);

        await harness.Service.StopAsync(Cancellation);
        Assert.AreEqual("connecting 1, disconnected", events.All);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("studio")]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task OptionsChange_NewEndpoint_Reconnects(string? name)
    {
        await using Harness harness = Build(new FakeObsServer(), name);
        ConnectionEvents events = new(harness.Client);
        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        harness.Change("ServerUri", "ws://second:4455");
        await events.WaitForAsync("connected", Cancellation);

        Assert.AreEqual(new Uri("ws://second:4455"), harness.Server.ConnectedTo[^1]);
        await harness.Service.StopAsync(Cancellation);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task OptionsChange_PerCallValue_KeepsConnection()
    {
        await using Harness harness = Build(new FakeObsServer());
        ConnectionEvents events = new(harness.Client);
        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        // The second change is there to wait for: changes are handled in order.
        harness.Change("RequestTimeout", "00:00:09");
        harness.Change("ServerUri", "ws://second:4455");
        await events.WaitForAsync("connected", Cancellation);

        Assert.HasCount(2, harness.Server.ConnectedTo);
        await harness.Service.StopAsync(Cancellation);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task OptionsChange_ReconnectFails_LaterChangeStillApplies()
    {
        FakeObsServer server = new();
        await using Harness harness = Build(server);
        ConnectionEvents events = new(harness.Client);
        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        server.RefuseConnections = true;
        harness.Change("ServerUri", "ws://second:4455");
        await events.WaitForAsync("failed 1", Cancellation);

        server.RefuseConnections = false;
        harness.Change("ServerUri", "ws://third:4455");
        await events.WaitForAsync("connected", Cancellation);

        Assert.AreEqual(new Uri("ws://third:4455"), server.ConnectedTo[^1]);
        await harness.Service.StopAsync(Cancellation);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task OptionsChange_Invalid_KeepsConnectionAndRequestsWorking()
    {
        using RecordingLogs logs = new();
        await using Harness harness = Build(new FakeObsServer(), logs: logs);
        ConnectionEvents events = new(harness.Client);
        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        // The options monitor validates while the configuration reloads.
        AggregateException refused = Assert.ThrowsExactly<AggregateException>(() =>
            harness.Change("ServerUri", "http://not-a-websocket")
        );
        Assert.IsInstanceOfType<OptionsValidationException>(refused.InnerException);

        Assert.IsTrue(harness.Client.IsConnected);
        _ = await harness.Client.CallAsync(
            new ObsRequest("StartRecord"),
            cancellationToken: Cancellation
        );
        _ = await harness.Client.CallAsync(
            new ObsRequest("StopRecord"),
            cancellationToken: Cancellation
        );
        Assert.ContainsSingle(
            static entry =>
                entry.Message.Contains(
                    "The changed options are not valid",
                    StringComparison.Ordinal
                ),
            logs.Entries
        );

        harness.Change("ServerUri", "ws://second:4455");
        await events.WaitForAsync("connected", Cancellation);

        Assert.HasCount(2, harness.Server.ConnectedTo);
        await harness.Service.StopAsync(Cancellation);
    }

    [TestMethod]
    [DataRow("Password", "changed")]
    [DataRow("Format", "MsgPack")]
    [DataRow("EventSubscriptions", "None")]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task OptionsChange_ValueOfTheHandshake_Reconnects(string key, string value)
    {
        await using Harness harness = Build(new FakeObsServer());
        ConnectionEvents events = new(harness.Client);
        await harness.Service.StartAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        harness.Change(key, value);
        await events.WaitForAsync("connected", Cancellation);

        Assert.HasCount(2, harness.Server.ConnectedTo);
        await harness.Service.StopAsync(Cancellation);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task NamedClient_OwnConnector_UsesItAlone()
    {
        FakeObsServer shared = new();
        FakeObsServer own = new();
        ServiceCollection services = new();
        _ = services.AddSingleton<IObsConnector>(shared);
        _ = services.AddKeyedSingleton<IObsConnector>("booth", own);
        _ = services.AddObsWebSocketClient("main", static o =>
            o.ServerUri = new Uri("ws://main:4455")
        );
        _ = services.AddObsWebSocketClient("booth", static o =>
            o.ServerUri = new Uri("ws://booth:4455")
        );
        await using ServiceProvider provider = services.BuildServiceProvider();

        await provider
            .GetRequiredKeyedService<ObsWebSocketClient>("main")
            .ConnectAsync(Cancellation);
        await provider
            .GetRequiredKeyedService<ObsWebSocketClient>("booth")
            .ConnectAsync(Cancellation);

        Assert.AreEqual(new Uri("ws://main:4455"), shared.ConnectedTo.Single());
        Assert.AreEqual(new Uri("ws://booth:4455"), own.ConnectedTo.Single());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task NamedClients_OwnOptions_EachConnectsWithItsOwn()
    {
        FakeObsServer server = new();
        ServiceCollection services = new();
        _ = services.AddLogging();
        _ = services.AddSingleton<IObsConnector>(server);
        _ = services.AddObsWebSocketClient("json", o =>
        {
            o.ServerUri = new Uri("ws://json:4455");
            o.EventSubscriptions = EventSubscription.None;
        });
        _ = services.AddObsWebSocketClient("pack", o =>
        {
            o.ServerUri = new Uri("ws://pack:4455");
            o.Format = SerializationFormat.MsgPack;
        });
        await using ServiceProvider provider = services.BuildServiceProvider();

        await provider
            .GetRequiredKeyedService<ObsWebSocketClient>("json")
            .ConnectAsync(Cancellation);
        Assert.AreEqual("obswebsocket.json", server.Socket.SubProtocol);

        // Zero is a choice; leaving the field out would subscribe to everything.
        Assert.AreEqual(0, server.Messages[^1].Data.GetProperty("eventSubscriptions").GetInt32());

        await provider
            .GetRequiredKeyedService<ObsWebSocketClient>("pack")
            .ConnectAsync(Cancellation);
        Assert.AreEqual("obswebsocket.msgpack", server.Socket.SubProtocol);
        Assert.AreSequenceEqual(
            new[] { new Uri("ws://json:4455"), new Uri("ws://pack:4455") },
            server.ConnectedTo.ToArray()
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task StopAsync_NotStarted_DoesNothing()
    {
        await using Harness harness = Build(new FakeObsServer());

        await harness.Service.StopAsync(Cancellation);

        Assert.IsFalse(harness.Client.IsConnected);
    }
}
