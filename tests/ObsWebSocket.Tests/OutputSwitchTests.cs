using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>Switching the stream, the recording and the virtual camera, and waiting until they are.</summary>
[TestClass]
public sealed class OutputSwitchTests
{
    private const int TestTimeout = 30_000;

    private static readonly Output[] _outputs =
    [
        new Output(
            "Stream",
            "StreamStateChanged",
            """{"outputActive":false,"outputReconnecting":false,"outputTimecode":"00:00:00.000","outputDuration":0,"outputCongestion":0,"outputBytes":0,"outputSkippedFrames":0,"outputTotalFrames":0}""",
            (client, on, timeout) => client.Stream.SetStreamActiveAndWaitAsync(on, timeout)
        ),
        new Output(
            "Record",
            "RecordStateChanged",
            """{"outputActive":false,"outputPaused":false,"outputTimecode":"00:00:00.000","outputDuration":0,"outputBytes":0}""",
            (client, on, timeout) => client.Record.SetRecordActiveAndWaitAsync(on, timeout)
        ),
        new Output(
            "VirtualCam",
            "VirtualcamStateChanged",
            """{"outputActive":false}""",
            (client, on, timeout) => client.Outputs.SetVirtualCamActiveAndWaitAsync(on, timeout)
        ),
    ];

    /// <summary>Gets the outputs that can be switched.</summary>
    public static IEnumerable<string> Outputs => _outputs.Select(output => output.Name);

    public TestContext TestContext { get; set; }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_On_WaitsUntilItHasStarted(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        FakeObsServer server = ServerWith(output, "STARTING", "STARTED");
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Started, await output.SetAsync(fake.Client, true, null));
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_StartFails_ReturnsStopped(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        FakeObsServer server = ServerWith(output, "STARTING", "STOPPED");
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Stopped, await output.SetAsync(fake.Client, true, null));
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_Off_WaitsUntilItHasStopped(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        FakeObsServer server = ServerWith(output, "STOPPING", "STOPPED")
            .Returns(StatusRequest(output), Active(output));
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Stopped, await output.SetAsync(fake.Client, false, null));
        Assert.Contains($"Stop{output.Name}", server.Requests.ToList());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_AlreadyThere_ReturnsItsState(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        FakeObsServer server = ServerWith(output)
            .Fails($"Start{output.Name}", (int)RequestStatusCode.OutputRunning)
            .Fails($"Stop{output.Name}", (int)RequestStatusCode.OutputNotRunning);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Stopped, await output.SetAsync(fake.Client, false, null));
        _ = server.Returns(StatusRequest(output), Active(output));
        Assert.AreEqual(OutputState.Started, await output.SetAsync(fake.Client, true, null));
    }

    // OBS still calls the output active after it said that it stopped, and ignores a start until it is done.
    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_OnWhileFinishing_StartsOnceObsIsDone(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        FakeObsServer server = ServerWith(output, "STARTING", "STARTED")
            .Returns(StatusRequest(output), Active(output));
        int starts = 0;
        _ = server.OnRequest($"Start{output.Name}", requestData =>
        {
            if (++starts is 1)
            {
                _ = server.Returns(StatusRequest(output), output.Status);
                return FakeObsServer.RequestOutcome.Success();
            }

            server.RaiseEvent(output.Event, StateOf("STARTED"));
            return FakeObsServer.RequestOutcome.Success();
        });
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Started, await output.SetAsync(fake.Client, true, null));
        Assert.AreEqual(2, starts);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_NoConfirmation_ThrowsTimeout(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            ServerWith(output),
            cancellationToken: TestContext.CancellationToken
        );

        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketTimeoutException>(() =>
            output.SetAsync(fake.Client, true, TimeSpan.FromMilliseconds(200))
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_ObsRefuses_ThrowsAtOnce(string name)
    {
        Output output = _outputs.Single(one => one.Name == name);
        FakeObsServer server = ServerWith(output)
            .Fails($"Start{output.Name}", (int)RequestStatusCode.InvalidResourceState);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ObsWebSocketRequestException refusal =
            await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
                output.SetAsync(fake.Client, true, TimeSpan.FromMinutes(1))
            );
        Assert.AreEqual(RequestStatusCode.InvalidResourceState, refusal.StatusCode);
    }

    private static string StatusRequest(Output output) => $"Get{output.Name}Status";

    private static string Active(Output output) =>
        output.Status.Replace(
            "\"outputActive\":false",
            "\"outputActive\":true",
            StringComparison.Ordinal
        );

    private static string StateOf(string state) =>
        $$"""{"outputActive":{{(state is "STARTED" ? "true" : "false")}},"outputState":"OBS_WEBSOCKET_OUTPUT_{{state}}","outputPath":null}""";

    private static FakeObsServer ServerWith(Output output, params string[] states)
    {
        FakeObsServer server = new FakeObsServer().Returns(StatusRequest(output), output.Status);
        return server
            .OnRequest($"Start{output.Name}", _ => Report())
            .OnRequest($"Stop{output.Name}", _ => Report());

        FakeObsServer.RequestOutcome Report()
        {
            foreach (string state in states)
            {
                server.RaiseEvent(output.Event, StateOf(state));
            }

            return FakeObsServer.RequestOutcome.Success(
                output.Name is "Record" ? """{"outputPath":"C:/clips/one.mkv"}""" : "{}"
            );
        }
    }

    /// <summary>One of the outputs that can be switched.</summary>
    /// <param name="Name">What the requests call it.</param>
    /// <param name="Event">The event that reports its state.</param>
    /// <param name="Status">What OBS says about it while it is off.</param>
    /// <param name="SetAsync">Switches it.</param>
    internal sealed record Output(
        string Name,
        string Event,
        string Status,
        Func<ObsWebSocketClient, bool, TimeSpan?, Task<OutputState>> SetAsync
    );
}
