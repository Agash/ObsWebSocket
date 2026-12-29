using System.Globalization;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Connection;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>Connecting, staying connected and disconnecting, against an OBS in memory.</summary>
[TestClass]
public sealed class ConnectTests(TestContext testContext)
{
    private const int TestTimeout = 30_000;

    private CancellationToken Cancellation => testContext.CancellationToken;

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_WithPassword_AnswersTheChallenge(SerializationFormat format)
    {
        FakeObsServer server = new() { Password = "secret" };
        await using var fake = FakeObsClient.Build(server, options =>
        {
            options.Password = "secret";
            options.Format = format;
            options.EventSubscriptions = EventSubscription.None;
        });
        ConnectionEvents events = new(fake.Client);

        await fake.Client.ConnectAsync(Cancellation);

        Assert.IsTrue(fake.Client.IsConnected);
        Assert.AreEqual(1, fake.Client.NegotiatedRpcVersion);
        Assert.AreEqual(EventSubscription.None, fake.Client.CurrentEventSubscriptions);
        Assert.AreEqual("connecting 1, connected", events.All);

        // Without the field OBS would subscribe to everything.
        Assert.AreEqual(0, server.Messages[0].Data.GetProperty("eventSubscriptions").GetInt32());
    }

    [TestMethod]
    [DataRow(null, DisplayName = "No password")]
    [DataRow("wrong", DisplayName = "Wrong password")]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_PasswordNotAccepted_FailsWithoutRetry(string? password)
    {
        FakeObsServer server = new() { Password = "secret" };
        await using var fake = FakeObsClient.Build(server, options =>
        {
            Reconnecting()(options);
            options.Password = password;
        });
        ConnectionEvents events = new(fake.Client);

        _ = await Assert.ThrowsExactlyAsync<AuthenticationFailureException>(() =>
            fake.Client.ConnectAsync(Cancellation)
        );

        Assert.AreEqual("connecting 1, refused 1, disconnected", events.All);
        Assert.IsInstanceOfType<AuthenticationFailureException>(events.LastReason);
        Assert.HasCount(1, server.ConnectedTo);
        Assert.IsTrue(server.Socket.IsDisposed);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_ClosedDuringTheHandshake_SaysWhy()
    {
        FakeObsServer server = new() { RejectIdentifyWith = 4010 };
        await using var fake = FakeObsClient.Build(server);

        ConnectionAttemptFailedException error =
            await Assert.ThrowsExactlyAsync<ConnectionAttemptFailedException>(() =>
                fake.Client.ConnectAsync(Cancellation)
            );

        Assert.Contains("4010", error.Message);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_NoGreeting_FailsAfterTheTimeout()
    {
        FakeTimeProvider time = new();
        await using var fake = FakeObsClient.Build(
            new FakeObsServer { StaySilent = true },
            timeProvider: time
        );

        Task connecting = fake.Client.ConnectAsync(Cancellation);
        Assert.IsFalse(connecting.IsCompleted);
        await AdvanceUntilAsync(time, connecting);

        ConnectionAttemptFailedException error =
            await Assert.ThrowsExactlyAsync<ConnectionAttemptFailedException>(() => connecting);
        Assert.Contains("5 s", error.Message);
    }

    [TestMethod]
    [DataRow(false, 3, 1, DisplayName = "Reconnecting off")]
    [DataRow(true, 0, 1, DisplayName = "No attempts allowed")]
    [DataRow(true, 3, 3, DisplayName = "Three attempts")]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_Unreachable_TriesAsOftenAsAllowed(
        bool reconnect,
        int maxAttempts,
        int expected
    )
    {
        using RecordingLogs logs = new();
        FakeObsServer server = new() { RefuseConnections = true };
        await using var fake = FakeObsClient.Build(
            server,
            options =>
            {
                Reconnecting(maxAttempts)(options);
                options.AutoReconnectEnabled = reconnect;
            },
            logs
        );
        ConnectionEvents events = new(fake.Client);

        ConnectionAttemptFailedException error =
            await Assert.ThrowsExactlyAsync<ConnectionAttemptFailedException>(() =>
                fake.Client.ConnectAsync(Cancellation)
            );

        Assert.HasCount(expected, server.RefusedTo);
        Assert.Contains("Connection refused.", error.Message);
        Assert.AreSame(error, events.LastReason);
        Assert.EndsWith(
            string.Create(CultureInfo.InvariantCulture, $"failed {expected}, disconnected"),
            events.All
        );

        // The last failure is the caller's to report; only the retries are worth a warning.
        Assert.AreEqual(expected - 1, logs.Entries.Count(entry => entry.Level == LogLevel.Warning));
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_ObsStartsLater_Connects()
    {
        FakeObsServer server = new() { RefuseConnections = true };
        await using var fake = FakeObsClient.Build(server, Reconnecting(-1));
        fake.Client.Connecting += (_, e) => server.RefuseConnections = e.AttemptNumber < 4;

        await fake.Client.ConnectAsync(Cancellation);

        Assert.HasCount(3, server.RefusedTo);
        Assert.IsTrue(fake.Client.IsConnected);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_Cancelled_StopsTheAttempts()
    {
        FakeObsServer server = new() { StaySilent = true };
        await using var fake = FakeObsClient.Build(server, Reconnecting(-1));
        ConnectionEvents events = new(fake.Client);
        using CancellationTokenSource cancel = new();

        Task connecting = fake.Client.ConnectAsync(cancel.Token);
        await events.WaitForAsync("connecting 1", Cancellation);
        await cancel.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => connecting);
        Assert.AreEqual("connecting 1, disconnected", events.All);
        Assert.IsNull(events.LastReason);

        server.StaySilent = false;
        await fake.Client.ConnectAsync(Cancellation);
        Assert.IsTrue(fake.Client.IsConnected);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_TokenCancelledAfterwards_StaysConnected()
    {
        using CancellationTokenSource cancel = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            new FakeObsServer(),
            cancellationToken: cancel.Token
        );

        await cancel.CancelAsync();
        _ = await fake.Client.CallAsync(
            new ObsRequest("GetVersion"),
            cancellationToken: Cancellation
        );

        Assert.IsTrue(fake.Client.IsConnected);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_Twice_Refused()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            new FakeObsServer(),
            cancellationToken: testContext.CancellationToken
        );

        _ = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            fake.Client.ConnectAsync(Cancellation)
        );
        Assert.IsTrue(fake.Client.IsConnected);
    }

    [TestMethod]
    public async Task ConnectAsync_InvalidOptions_Refused()
    {
        await using ObsWebSocketClient client = new(new ObsWebSocketClientOptions());

        _ = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() =>
            client.ConnectAsync(Cancellation)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ConnectAsync_OptionsChangedInBetween_UsesTheNewFormat()
    {
        FakeObsServer server = new();
        ObsWebSocketClientOptions options = new()
        {
            ServerUri = new Uri("ws://fake-obs:4455"),
            AutoReconnectEnabled = false,
        };
        await using ObsWebSocketClient client = new(Options.Create(options), connector: server);
        await client.ConnectAsync(Cancellation);
        string first = server.Socket.SubProtocol;
        await client.DisconnectAsync(cancellationToken: Cancellation);

        options.Format = SerializationFormat.MsgPack;
        await client.ConnectAsync(Cancellation);

        Assert.AreEqual("obswebsocket.json", first);
        Assert.AreEqual("obswebsocket.msgpack", server.Socket.SubProtocol);
    }

    [TestMethod]
    [DataRow(true, DisplayName = "OBS closes")]
    [DataRow(false, DisplayName = "The network breaks")]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Connection_Lost_Reconnects(bool closes)
    {
        FakeObsServer server = new();
        await using var fake = FakeObsClient.Build(server, Reconnecting());
        ConnectionEvents events = new(fake.Client);
        await fake.Client.ConnectAsync(Cancellation);
        await events.WaitForAsync("connected", Cancellation);

        if (closes)
        {
            server.CloseFromServer(1001, "OBS is going away");
        }
        else
        {
            server.Socket.Break();
        }

        await events.WaitForAsync("connected", Cancellation);
        Assert.IsTrue(fake.Client.IsConnected);
        Assert.IsNotNull(events.LastReason);
        Assert.AreEqual("connecting 1, connected, lost, connecting 1, connected", events.All);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Connection_LostWithReconnectingOff_StaysDisconnectedAndSaysWhy()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: testContext.CancellationToken
        );
        ConnectionEvents events = new(fake.Client);

        server.CloseFromServer(1001, "OBS is going away");
        await events.WaitForAsync("disconnected", Cancellation);

        Assert.IsFalse(fake.Client.IsConnected);
        Assert.IsNotNull(events.LastReason);
        Assert.Contains("OBS is going away", events.LastReason.Message);
        Assert.HasCount(1, server.ConnectedTo);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Connection_PasswordChangedWhileConnected_StopsReconnecting()
    {
        FakeObsServer server = new();
        await using var fake = FakeObsClient.Build(server, Reconnecting(-1));
        ConnectionEvents events = new(fake.Client);
        await fake.Client.ConnectAsync(Cancellation);

        server.CloseFromServer((int)WebSocketCloseCode.AuthenticationFailed);
        await events.WaitForAsync("disconnected", Cancellation);

        Assert.IsInstanceOfType<AuthenticationFailureException>(events.LastReason);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Disconnected_HandlerConnectsAgain_Connects()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: testContext.CancellationToken
        );
        TaskCompletionSource<Task> again = new(TaskCreationOptions.RunContinuationsAsynchronously);
        fake.Client.Disconnected += (_, _) =>
            again.TrySetResult(fake.Client.ConnectAsync(Cancellation));

        server.CloseFromServer(1001);
        await again.Task.Unwrap().WaitAsync(Cancellation);

        Assert.IsTrue(fake.Client.IsConnected);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task DisconnectAsync_Connected_SaysGoodbyeWithoutAReason()
    {
        using RecordingLogs logs = new();
        FakeObsServer server = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            Reconnecting(),
            logs,
            testContext.CancellationToken
        );
        ConnectionEvents events = new(fake.Client);

        await Task.WhenAll(
            fake.Client.DisconnectAsync(
                WebSocketCloseStatus.EndpointUnavailable,
                "Closing down",
                Cancellation
            ),
            fake.Client.DisconnectAsync(
                WebSocketCloseStatus.EndpointUnavailable,
                "Closing down",
                Cancellation
            )
        );

        Assert.IsFalse(fake.Client.IsConnected);
        Assert.AreEqual("disconnected", events.All);
        Assert.IsNull(events.LastReason);
        Assert.AreEqual(
            (WebSocketCloseStatus.EndpointUnavailable, "Closing down"),
            server.Socket.ClosedWith
        );
        Assert.DoesNotContain(entry => entry.Level >= LogLevel.Warning, logs.Entries);
        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(() =>
            fake.Client.General.GetVersionAsync(Cancellation)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task DisconnectAsync_ObsDoesNotAnswer_EndsAnyway()
    {
        FakeTimeProvider time = new();
        FakeObsServer server = new();
        await using var fake = FakeObsClient.Build(server, timeProvider: time);
        await fake.Client.ConnectAsync(Cancellation);
        server.Socket.IgnoreClose = true;

        Task disconnecting = fake.Client.DisconnectAsync(cancellationToken: Cancellation);
        await AdvanceUntilAsync(time, disconnecting);

        await disconnecting;
        Assert.IsTrue(server.Socket.IsDisposed);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task DisconnectAsync_WhileWaitingToReconnect_StopsAtOnce()
    {
        FakeObsServer server = new() { RefuseConnections = true };
        await using var fake = FakeObsClient.Build(server, options =>
        {
            Reconnecting(-1)(options);
            options.InitialReconnectDelay = TimeSpan.FromHours(1);
            options.MaxReconnectDelay = TimeSpan.FromHours(1);
        });
        ConnectionEvents events = new(fake.Client);

        Task connecting = fake.Client.ConnectAsync(Cancellation);
        await events.WaitForAsync("failed 1", Cancellation);
        await fake.Client.DisconnectAsync(cancellationToken: Cancellation);

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => connecting);
        Assert.AreEqual("connecting 1, failed 1, disconnected", events.All);
    }

    [TestMethod]
    public async Task DisposeAsync_Twice_ThenConnect_Refused()
    {
        ObsWebSocketClient client = new(
            new ObsWebSocketClientOptions { ServerUri = new Uri("ws://localhost:4455") }
        );
        await client.DisconnectAsync(cancellationToken: Cancellation);
        await client.DisposeAsync();
        await client.DisposeAsync();

        _ = await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
            client.ConnectAsync(Cancellation)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ReconnectDelays_Registered_AreAskedWithTheNumberOfTheRetry()
    {
        RecordingDelays delays = new();
        await using ObsWebSocketClient client = new(
            Options.Create(
                new ObsWebSocketClientOptions
                {
                    ServerUri = new Uri("ws://fake-obs:4455"),
                    MaxReconnectAttempts = 3,
                }
            ),
            connector: new FakeObsServer { RefuseConnections = true },
            reconnectDelays: delays
        );

        _ = await Assert.ThrowsExactlyAsync<ConnectionAttemptFailedException>(() =>
            client.ConnectAsync(Cancellation)
        );

        Assert.AreSequenceEqual([0, 1], delays.Asked);
    }

    [TestMethod]
    [DataRow(0, 1000)]
    [DataRow(1, 2000)]
    [DataRow(2, 4000)]
    [DataRow(9, 5000)]
    public async Task GetDelayAsync_EachRetry_GrowsToTheLongestDelay(int retry, int expectedMs)
    {
        ReconnectDelays delays = new(
            ObsConnectionSettings.Capture(
                new ObsWebSocketClientOptions
                {
                    ServerUri = new Uri("ws://localhost:4455"),
                    InitialReconnectDelay = TimeSpan.FromSeconds(1),
                    ReconnectBackoffMultiplier = 2,
                    MaxReconnectDelay = TimeSpan.FromSeconds(5),
                }
            )
        );

        double delay = (await delays.GetDelayAsync(retry, Cancellation)).TotalMilliseconds;

        // A quarter up or down, so that many clients do not come back at the same moment.
        Assert.IsInRange(expectedMs * 0.75, expectedMs * 1.25, delay);
    }

    private static Action<ObsWebSocketClientOptions> Reconnecting(int maxAttempts = 3) =>
        options =>
        {
            options.AutoReconnectEnabled = true;
            options.MaxReconnectAttempts = maxAttempts;
            options.InitialReconnectDelay = TimeSpan.Zero;
        };

    /// <summary>Moves the clock until a task ends. Its timers start as it goes along.</summary>
    private async Task AdvanceUntilAsync(FakeTimeProvider time, Task task)
    {
        while (!task.IsCompleted)
        {
            time.Advance(TimeSpan.FromSeconds(1));
            _ = await Task.WhenAny(
                task,
                Task.Delay(TimeSpan.FromMilliseconds(1), TimeProvider.System, Cancellation)
            );
        }
    }

    private sealed class RecordingDelays : IObsReconnectDelays
    {
        public List<int> Asked { get; } = [];

        public ValueTask<TimeSpan> GetDelayAsync(
            int retryIndex,
            CancellationToken cancellationToken = default
        )
        {
            Asked.Add(retryIndex);
            return ValueTask.FromResult(TimeSpan.Zero);
        }
    }
}
