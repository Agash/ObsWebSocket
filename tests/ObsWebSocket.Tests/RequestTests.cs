using System.Diagnostics.Metrics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Connection;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.DependencyInjection;
using ObsWebSocket.Tests.Fakes;
using Polly;

namespace ObsWebSocket.Tests;

/// <summary>Requests, batches and events over both formats, against an OBS in memory.</summary>
[TestClass]
public sealed partial class RequestTests(TestContext testContext)
{
    private const int TestTimeout = 30_000;
    private const string Version = """
        {"obsVersion":"32.2.2","obsWebSocketVersion":"5.7.0","rpcVersion":1,"availableRequests":["GetVersion"],
        "supportedImageFormats":["png"],"platform":"windows","platformDescription":"Windows 11"}
        """;

    private CancellationToken Cancellation => testContext.CancellationToken;

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_ProtocolTypes_SentAndRead(SerializationFormat format)
    {
        FakeObsServer server = new FakeObsServer()
            .Returns("GetVersion", Version)
            .Returns("GetInputMute", """{"inputMuted":true}""");
        await using FakeObsClient fake = await ConnectAsync(server, format);

        GetVersionResponseData version = await fake.Client.General.GetVersionAsync(Cancellation);
        GetInputMuteResponseData mute = await fake.Client.Inputs.GetInputMuteAsync(
            new GetInputMuteRequestData { InputName = "Mikrofon ü" },
            Cancellation
        );

        Assert.AreEqual("32.2.2", version.ObsVersion);
        Assert.IsTrue(mute.InputMuted);
        Assert.IsFalse(server.Messages[1].Data.TryGetProperty("requestData", out _));

        // A field without a value stays out, because OBS refuses null for most of them.
        Assert.AreEqual(
            """{"inputName":"Mikrofon ü"}""",
            JsonSerializer
                .Serialize(server.DataOf("GetInputMute"), RequestTestJson.Default.JsonElement)
                .Replace("\\u00FC", "ü", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_OwnTypesAndJson_SentAndRead(SerializationFormat format)
    {
        FakeObsServer server = new();
        _ = server.OnRequest("CallVendorRequest", data =>
            FakeObsServer.RequestOutcome.Success(Wire.Required(data).GetRawText())
        );
        await using FakeObsClient fake = await ConnectAsync(server, format);
        Point point = new(3, "three", [1.5, -2]);

        ObsPayload typed = await fake.Client.CallAsync(
            ObsRequest.Create("CallVendorRequest", point, RequestTestJson.Default.Point),
            cancellationToken: Cancellation
        );
        ObsPayload json = await fake.Client.CallAsync(
            ObsRequest.Create(
                "CallVendorRequest",
                JsonElement.Parse("""{"number":3,"name":null,"nested":{"deep":[true,{}]}}""")
            ),
            cancellationToken: Cancellation
        );

        Point? read = typed.Read(RequestTestJson.Default.Point);
        Assert.IsNotNull(read);
        Assert.AreEqual(point.Name, read.Name);
        Assert.AreSequenceEqual(point.Values, read.Values);
        Assert.AreEqual(
            """{"number":3,"name":null,"nested":{"deep":[true,{}]}}""",
            json.ToString()
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_NoDataInTheAnswer_EmptyOrAnError()
    {
        FakeObsServer server = new();
        _ = server.OnRequest("GetStats", _ =>
            FakeObsServer.RequestOutcome.Success(responseJson: null)
        );
        await using FakeObsClient fake = await ConnectAsync(server);

        ObsPayload payload = await fake.Client.CallAsync(
            new ObsRequest("GetStats"),
            cancellationToken: Cancellation
        );

        Assert.IsTrue(payload.IsEmpty);
        Assert.IsNull(payload.ToJson());
        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketSerializationException>(() =>
            fake.Client.General.GetStatsAsync(Cancellation)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_ObsRefuses_ThrowsWithTheStatus()
    {
        FakeObsServer server = new FakeObsServer().Fails("GetSceneItemId", 600);
        await using FakeObsClient fake = await ConnectAsync(server);

        ObsWebSocketRequestException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
                fake.Client.CallAsync(
                    new ObsRequest("GetSceneItemId"),
                    cancellationToken: Cancellation
                )
            );

        Assert.AreEqual(RequestStatusCode.ResourceNotFound, error.StatusCode);
        Assert.AreEqual("GetSceneItemId", error.RequestType);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_NoAnswer_TimesOutAndTheConnectionGoesOn()
    {
        FakeTimeProvider time = new();
        FakeObsServer server = new();
        _ = server.OnRequest("GetStats", _ => FakeObsServer.RequestOutcome.NoReply);
        await using var fake = FakeObsClient.Build(server, timeProvider: time);
        await fake.Client.ConnectAsync(Cancellation);

        Task call = fake.Client.CallAsync(
            new ObsRequest("GetStats"),
            TimeSpan.FromMinutes(1),
            Cancellation
        );
        time.Advance(TimeSpan.FromSeconds(59));
        Assert.IsFalse(call.IsCompleted);
        time.Advance(TimeSpan.FromSeconds(1));

        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketTimeoutException>(() => call);
        _ = await fake.Client.CallAsync(
            new ObsRequest("GetVersion"),
            cancellationToken: Cancellation
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_Cancelled_ThrowsAndTheConnectionGoesOn()
    {
        FakeObsServer server = new();
        _ = server.OnRequest("GetStats", _ => FakeObsServer.RequestOutcome.NoReply);
        await using FakeObsClient fake = await ConnectAsync(server);
        using CancellationTokenSource cancel = new();

        Task call = fake.Client.CallAsync(
            new ObsRequest("GetStats"),
            cancellationToken: cancel.Token
        );
        await cancel.CancelAsync();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => call);
        _ = await fake.Client.CallAsync(
            new ObsRequest("GetVersion"),
            cancellationToken: Cancellation
        );
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_ConnectionEnds_SaysSoInsteadOfCancelled(bool lost)
    {
        FakeObsServer server = new();
        _ = server.OnRequest("GetStats", _ => FakeObsServer.RequestOutcome.NoReply);
        await using FakeObsClient fake = await ConnectAsync(server);

        Task call = fake.Client.CallAsync(
            new ObsRequest("GetStats"),
            cancellationToken: Cancellation
        );
        if (lost)
        {
            server.CloseFromServer(1001, "OBS is going away");
        }
        else
        {
            await fake.Client.DisconnectAsync(cancellationToken: Cancellation);
        }

        ObsWebSocketNotConnectedException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(() => call);
        Assert.AreEqual(lost, error.InnerException is not null);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_SendFails_ThrowsNotConnected()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await ConnectAsync(server);
        server.Socket.BreakSends = true;

        ObsWebSocketNotConnectedException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(() =>
                fake.Client.CallAsync(new ObsRequest("GetStats"), cancellationToken: Cancellation)
            );

        Assert.Contains("The wire is cut.", error.Message);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_UnknownType_NamesIt()
    {
        await using FakeObsClient fake = await ConnectAsync(new FakeObsServer());

        ObsWebSocketSerializationException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketSerializationException>(() =>
                fake.Client.CallAsync(
                    ObsRequest.Create("Anything", new Point(1, "one", [])),
                    cancellationToken: Cancellation
                )
            );

        Assert.Contains(nameof(Point), error.Message);
    }

    [TestMethod]
    [DataRow(true, RequestStatusCode.NotReady, 2, DisplayName = "Not ready, retries on")]
    [DataRow(false, RequestStatusCode.NotReady, 1, DisplayName = "Not ready, retries off")]
    [DataRow(true, RequestStatusCode.ResourceNotFound, 1, DisplayName = "Another failure")]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task CallAndBatch_FailsOnce_RetriedOnlyWhenNotReady(
        bool enabled,
        RequestStatusCode code,
        int expectedSends
    )
    {
        FakeObsServer server = new();
        int sends = 0;
        _ = server.OnRequest("GetStats", _ =>
            Interlocked.Increment(ref sends) == 1
                ? FakeObsServer.RequestOutcome.Failure((int)code)
                : FakeObsServer.RequestOutcome.Success()
        );
        await using FakeObsClient fake = await ConnectAsync(server, configure: options =>
        {
            options.NotReadyRetry.Enabled = enabled;
            options.NotReadyRetry.InitialDelay = TimeSpan.Zero;
            options.NotReadyRetry.MaxDelay = TimeSpan.Zero;
        });

        Task call = fake.Client.CallAsync(
            new ObsRequest("GetStats"),
            cancellationToken: Cancellation
        );
        if (expectedSends == 1)
        {
            _ = await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() => call);
        }
        else
        {
            await call;
        }

        Assert.AreEqual(expectedSends, sends);
        sends = 0;
        BatchResults batch = await fake.Client.CallBatchAsync(
            [new ObsRequest("GetStats")],
            cancellationToken: Cancellation
        );
        Assert.AreEqual(expectedSends == 2, batch.AllSucceeded());
        Assert.AreEqual(expectedSends, sends);
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Batch_MixedResults_InTheOrderOfTheRequests(SerializationFormat format)
    {
        FakeObsServer server = new FakeObsServer { ShuffleBatches = true }
            .Returns("GetVersion", Version)
            .Fails("GetSceneItemId", 600);
        await using FakeObsClient fake = await ConnectAsync(server, format);
        BatchRef<GetVersionResponseData> version = default;

        BatchResults results = await fake.Client.CallBatchAsync(
            batch =>
            {
                version = batch.General.GetVersion();
                _ = batch.Add("GetSceneItemId", JsonElement.Parse("""{"sceneName":"Live"}"""));
                _ = batch.Scenes.SetCurrentProgramScene(new(sceneName: "Live"));
            },
            RequestBatchExecutionType.SerialFrame,
            haltOnFailure: false,
            cancellationToken: Cancellation
        );

        Assert.AreSequenceEqual(
            ["GetVersion", "GetSceneItemId", "SetCurrentProgramScene"],
            [.. results.Select(result => result.RequestType)]
        );
        Assert.AreEqual("32.2.2", results.Get(version).ObsVersion);
        Assert.IsFalse(results.AllSucceeded());
        JsonElement sent = server.Messages[^1].Data;
        Assert.AreEqual(1, sent.GetProperty("executionType").GetInt32());
        Assert.IsFalse(sent.GetProperty("haltOnFailure").GetBoolean());
        Assert.AreEqual(
            "Live",
            sent.GetProperty("requests")[2]
                .GetProperty("requestData")
                .GetProperty("sceneName")
                .GetString()
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Batch_HaltedByAFailure_HasNoResultForTheRest()
    {
        FakeObsServer server = new FakeObsServer().Fails("GetSceneItemId", 600);
        await using FakeObsClient fake = await ConnectAsync(server);
        BatchRef<GetVersionResponseData> notRun = default;

        BatchResults results = await fake.Client.CallBatchAsync(
            batch =>
            {
                _ = batch.Add("GetStats");
                _ = batch.Add("GetSceneItemId");
                notRun = batch.General.GetVersion();
            },
            RequestBatchExecutionType.SerialRealtime,
            haltOnFailure: true,
            cancellationToken: Cancellation
        );

        Assert.HasCount(2, results);
        Assert.IsTrue(results[0].Status.Result);
        Assert.IsFalse(results[1].Status.Result);
        Assert.IsFalse(results.TryGet(notRun, out _));
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Call_NotConnected_Refused()
    {
        FakeObsServer server = new();
        await using var fake = FakeObsClient.Build(server);
        await fake.Client.DisconnectAsync(cancellationToken: Cancellation);
        await RefusedAsync();

        await fake.Client.ConnectAsync(Cancellation);
        await fake.Client.DisconnectAsync(cancellationToken: Cancellation);
        await RefusedAsync();
        Assert.IsEmpty(server.Requests);

        async Task RefusedAsync()
        {
            _ = await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(() =>
                fake.Client.CallAsync(new ObsRequest("GetStats"), cancellationToken: Cancellation)
            );
            _ = await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(() =>
                fake.Client.CallBatchAsync(
                    [new ObsRequest("GetStats")],
                    cancellationToken: Cancellation
                )
            );
            _ = await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(() =>
                fake.Client.ReidentifyAsync(EventSubscription.All, cancellationToken: Cancellation)
            );
        }
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Batch_Empty_SendsNothing()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await ConnectAsync(server);

        Assert.IsEmpty(await fake.Client.CallBatchAsync([], cancellationToken: Cancellation));
        Assert.HasCount(1, server.Messages);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Batch_NoAnswer_WaitsLongerForMoreRequests()
    {
        FakeTimeProvider time = new();
        FakeObsServer server = new() { IgnoreBatches = true };
        await using var fake = FakeObsClient.Build(server, timeProvider: time);
        await fake.Client.ConnectAsync(Cancellation);

        Task call = fake.Client.CallBatchAsync(
            Enumerable.Repeat(new ObsRequest("GetStats"), 4),
            cancellationToken: Cancellation
        );
        time.Advance(TimeSpan.FromSeconds(19));
        Assert.IsFalse(call.IsCompleted);
        time.Advance(TimeSpan.FromSeconds(1));

        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketTimeoutException>(() => call);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Reidentify_Concurrent_BothAnswered()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await ConnectAsync(server);

        await Task.WhenAll(
            fake.Client.ReidentifyAsync(EventSubscription.Scenes, cancellationToken: Cancellation),
            fake.Client.ReidentifyAsync(EventSubscription.Scenes, cancellationToken: Cancellation)
        );
        await fake.Client.ReidentifyAsync(cancellationToken: Cancellation);

        Assert.AreEqual(EventSubscription.Scenes, fake.Client.CurrentEventSubscriptions);
        Assert.IsFalse(server.Messages[^1].Data.TryGetProperty("eventSubscriptions", out _));
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Reidentify_NoAnswer_TimesOutAndKeepsTheSubscriptions()
    {
        FakeTimeProvider time = new();
        FakeObsServer server = new() { IgnoreReidentify = true };
        await using var fake = FakeObsClient.Build(server, timeProvider: time);
        _ = await Assert.ThrowsAsync<ObsWebSocketNotConnectedException>(() =>
            fake.Client.ReidentifyAsync(EventSubscription.None, cancellationToken: Cancellation)
        );
        await fake.Client.ConnectAsync(Cancellation);

        Task change = fake.Client.ReidentifyAsync(
            EventSubscription.None,
            cancellationToken: Cancellation
        );
        time.Advance(TimeSpan.FromSeconds(5));

        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketTimeoutException>(() => change);
        Assert.AreEqual(EventSubscription.All, fake.Client.CurrentEventSubscriptions);
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Events_UnusableMessagesAndThrowingHandlers_NextEventStillArrives(
        SerializationFormat format
    )
    {
        using RecordingLogs logs = new();
        FakeObsServer server = new();
        await using FakeObsClient fake = await ConnectAsync(server, format, logs: logs);
        fake.Client.StudioModeStateChanged += (_, _) =>
            throw new InvalidOperationException("My handler is broken.");

        server.PushRaw("this is no message");
        server.PushRaw("""{"op":5}""");
        server.PushRaw("""{"op":99,"d":{}}""");
        server.PushRaw(
            """{"op":7,"d":{"requestType":"X","requestId":"nobody","requestStatus":{"result":true,"code":100}}}"""
        );
        server.RaiseEvent("FromTheFuture");
        server.RaiseEvent("SceneNameChanged", """{"sceneName":{"no":"text"}}""");
        server.RaiseEvent("StudioModeStateChanged", """{"studioModeEnabled":true}""");
        Task<CurrentProgramSceneChangedEventArgs> wait =
            fake.Client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(Cancellation);
        server.RaiseEvent(
            "CurrentProgramSceneChanged",
            """{"sceneName":"Live","sceneUuid":"p","addedLater":1}"""
        );

        Assert.AreEqual("Live", (await wait).EventData.SceneName);
        Assert.IsTrue(fake.Client.IsConnected);
        string[] problems =
        [
            .. logs
                .Entries.Where(entry => entry.Level >= LogLevel.Warning)
                .Select(entry => entry.Message),
        ];
        Assert.HasCount(7, problems, string.Join(Environment.NewLine, problems));
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task CustomEvent_AnyObject_IsTheEventData(SerializationFormat format)
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await ConnectAsync(server, format);

        Task<CustomEventEventArgs> wait = fake.Client.WaitForEventAsync<CustomEventEventArgs>(
            Cancellation
        );
        server.RaiseEvent("CustomEvent", """{"mine":{"answer":42}}""");

        JsonElement data = Wire.Required((await wait).EventData.EventData);
        Assert.AreEqual(42, data.GetProperty("mine").GetProperty("answer").GetInt32());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Receive_LargeMessage_ArrivesUpToTheLimit(bool overLimit)
    {
        const int Size = 300_000;
        FakeObsServer server = new();
        await using FakeObsClient fake = await ConnectAsync(server, configure: options =>
            options.MaxIncomingMessageBytes = overLimit ? Size : Size * 2
        );
        ConnectionEvents events = new(fake.Client);
        Task<CurrentProgramSceneChangedEventArgs> wait =
            fake.Client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(Cancellation);

        server.RaiseEvent(
            "CurrentProgramSceneChanged",
            $$"""{"sceneName":"{{new string('x', Size)}}","sceneUuid":"p"}"""
        );

        if (overLimit)
        {
            await events.WaitForAsync("disconnected", Cancellation);
            Assert.IsInstanceOfType<ObsWebSocketMessageTooLargeException>(events.LastReason);
        }
        else
        {
            Assert.HasCount(Size, (await wait).EventData.SceneName);
        }
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task WithRequestPipeline_NamedClients_EachUsesItsOwn()
    {
        FakeObsServer server = new FakeObsServer().Fails("GetStats", 207);
        ServiceCollection services = new();
        _ = services.AddSingleton<IObsConnector>(server);
        _ = services
            .AddObsWebSocketClient("retrying", static o =>
                o.ServerUri = new Uri("ws://localhost:4455")
            )
            .WithRequestPipeline(static _ =>
                new ResiliencePipelineBuilder()
                    .AddRetry(
                        ObsWebSocketResilience.CreateNotReadyRetry(
                            new() { MaxRetryAttempts = 2, InitialDelay = TimeSpan.Zero }
                        )
                    )
                    .Build()
            );
        _ = services.AddObsWebSocketClient("plain", static o =>
            o.ServerUri = new Uri("ws://localhost:4455")
        );
        await using ServiceProvider provider = services.BuildServiceProvider();

        Assert.AreEqual(3, await CountAsync("retrying"));
        Assert.AreEqual(1, await CountAsync("plain"));

        async Task<int> CountAsync(string name)
        {
            ObsWebSocketClient client = provider.GetRequiredKeyedService<ObsWebSocketClient>(name);
            await client.ConnectAsync(Cancellation);
            int before = server.Messages.Count(static message => message.OpCode == 6);
            _ = await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
                client.CallAsync(new ObsRequest("GetStats"), cancellationToken: Cancellation)
            );
            return server.Messages.Count(static message => message.OpCode == 6) - before;
        }
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Metrics_RequestsAndEvents_AreCounted()
    {
        await using FakeObsClient fake = await ConnectAsync(
            new FakeObsServer().Fails("GetSceneItemId", 600)
        );
        Dictionary<string, double> counts = [];
        using MeterListener listener = new();
        IMeterFactory meters = fake.Services.GetRequiredService<IMeterFactory>();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (ReferenceEquals(instrument.Meter.Scope, meters))
            {
                l.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>(
            (instrument, value, _, _) =>
                counts[instrument.Name] = counts.GetValueOrDefault(instrument.Name) + value
        );
        listener.Start();

        _ = await fake.Client.CallAsync(
            new ObsRequest("GetStats"),
            cancellationToken: Cancellation
        );
        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
            fake.Client.CallAsync(new ObsRequest("GetSceneItemId"), cancellationToken: Cancellation)
        );

        Assert.AreEqual(2, counts["obsws.requests.sent"]);
        Assert.AreEqual(1, counts["obsws.requests.failed"]);

        await using IAsyncEnumerator<CurrentProgramSceneChangedEventArgs> slow = fake
            .Client.Scenes.CurrentProgramSceneChangedStream(
                capacity: 1,
                cancellationToken: Cancellation
            )
            .GetAsyncEnumerator(Cancellation);
        ValueTask<bool> first = slow.MoveNextAsync();
        Task last = fake.Client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
            e => e.EventData.SceneName == "9",
            TimeSpan.FromSeconds(10),
            Cancellation
        );
        for (int i = 0; i < 10; i++)
        {
            fake.Server.RaiseEvent(
                "CurrentProgramSceneChanged",
                string.Create(
                    CultureInfo.InvariantCulture,
                    $$"""{"sceneName":"{{i}}","sceneUuid":"u"}"""
                )
            );
        }

        await last;
        Assert.IsTrue(await first);
        Assert.AreEqual(10, counts["obsws.events.received"]);
        Assert.IsGreaterThan(0, counts["obsws.events.dropped"]);
    }

    private Task<FakeObsClient> ConnectAsync(
        FakeObsServer server,
        SerializationFormat format = SerializationFormat.Json,
        Action<ObsWebSocketClientOptions>? configure = null,
        ILoggerProvider? logs = null
    ) =>
        FakeObsClient.ConnectAsync(
            server,
            options =>
            {
                options.Format = format;
                configure?.Invoke(options);
            },
            logs,
            Cancellation
        );

    internal sealed record Point(int Number, string Name, double[] Values);

    [JsonSourceGenerationOptions(
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
    )]
    [JsonSerializable(typeof(Point))]
    [JsonSerializable(typeof(JsonElement))]
    internal sealed partial class RequestTestJson : JsonSerializerContext;
}
