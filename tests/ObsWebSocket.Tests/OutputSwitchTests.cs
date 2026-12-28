using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>Switching the stream, the recording and the virtual camera, and waiting until they are.</summary>
[TestClass]
public sealed class OutputSwitchTests
{
    private const int TestTimeout = 30_000;

    /// <summary>One of the outputs that can be switched.</summary>
    /// <param name="Name">What the requests call it.</param>
    /// <param name="Event">The event that reports its state.</param>
    /// <param name="Status">What OBS says about it while it is off.</param>
    /// <param name="SetAsync">Switches it.</param>
    public sealed record Output(
        string Name,
        string Event,
        string Status,
        Func<ObsWebSocketClient, bool, TimeSpan?, Task<OutputState>> SetAsync
    );

    /// <summary>Gets the outputs that can be switched.</summary>
    public static IEnumerable<TestDataRow<Output>> Outputs =>
        new[]
        {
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
        }.Select(output => new TestDataRow<Output>(output) { DisplayName = output.Name });

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_On_WaitsUntilItHasStarted(Output output)
    {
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
    public async Task SetActive_StartFails_ReturnsStopped(Output output)
    {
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
    public async Task SetActive_Off_WaitsUntilItHasStopped(Output output)
    {
        FakeObsServer server = ServerWith(output, "STOPPING", "STOPPED")
            .Returns(StatusRequest(output), Active(output));
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Stopped, await output.SetAsync(fake.Client, false, null));
        CollectionAssert.Contains(server.Requests.ToList(), $"Stop{output.Name}");
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_AlreadyThere_SendsNothing(Output output)
    {
        FakeObsServer server = ServerWith(output);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(OutputState.Stopped, await output.SetAsync(fake.Client, false, null));
        _ = server.Returns(StatusRequest(output), Active(output));
        Assert.AreEqual(OutputState.Started, await output.SetAsync(fake.Client, true, null));

        Assert.DoesNotContain($"Stop{output.Name}", server.Requests.ToList());
        Assert.DoesNotContain($"Start{output.Name}", server.Requests.ToList());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    [DynamicData(nameof(Outputs))]
    public async Task SetActive_NoConfirmation_ThrowsTimeout(Output output)
    {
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
    public async Task SetActive_ObsRefuses_ThrowsAtOnce(Output output)
    {
        FakeObsServer server = ServerWith(output)
            .Fails($"Start{output.Name}", (int)RequestStatusCode.OutputRunning);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ObsWebSocketRequestException refusal =
            await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
                output.SetAsync(fake.Client, true, TimeSpan.FromMinutes(1))
            );
        Assert.AreEqual(RequestStatusCode.OutputRunning, refusal.StatusCode);
    }

    private static string StatusRequest(Output output) => $"Get{output.Name}Status";

    private static string Active(Output output) =>
        output.Status.Replace(
            "\"outputActive\":false",
            "\"outputActive\":true",
            StringComparison.Ordinal
        );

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
                server.RaiseEvent(
                    output.Event,
                    $$"""{"outputActive":{{(state is "STARTED" ? "true" : "false")}},"outputState":"OBS_WEBSOCKET_OUTPUT_{{state}}","outputPath":null}"""
                );
            }

            return FakeObsServer.RequestOutcome.Success(
                output.Name is "Record" ? """{"outputPath":"C:/clips/one.mkv"}""" : "{}"
            );
        }
    }

    public TestContext TestContext { get; set; }
}
