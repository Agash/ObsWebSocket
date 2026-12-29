using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Batches against a running OBS.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveBatchTests(TestContext testContext) : LiveTest(testContext)
{
    private const string Absent = "obsws-test-absent";

    [TestMethod]
    [BothFormats]
    public async Task CallBatchAsync_SameRequestSeveralTimes_EachReferenceGetsItsOwnAnswer(
        SerializationFormat format
    )
    {
        LiveScene obs = await ArrangeAsync(format);
        ObsBatchBuilder batch = [];
        BatchRef<GetInputSettingsResponseData> color = batch.Inputs.GetInputSettings(
            new(inputName: obs.Color)
        );
        BatchRef<GetVersionResponseData> version = batch.General.GetVersion();
        _ = batch.General.Sleep(new(sleepMillis: 25));
        BatchRef<GetInputSettingsResponseData> audio = batch.Inputs.GetInputSettings(
            new(inputName: obs.Audio)
        );
        BatchRef<GetInputSettingsResponseData> again = batch.Inputs.GetInputSettings(
            new(inputName: obs.Color)
        );

        BatchResults results = await obs.Client.CallBatchAsync(
            batch,
            RequestBatchExecutionType.SerialRealtime,
            cancellationToken: Token
        );

        Assert.HasCount(5, results);
        Assert.IsTrue(results.AllSucceeded());
        Assert.AreEqual(obs.Kinds.Color, results.Get(color).InputKind);
        Assert.IsNotEmpty(results.Get(version).ObsVersion);
        Assert.AreEqual(obs.Kinds.AudioCapture, results.Get(audio).InputKind);
        Assert.AreEqual(obs.Kinds.Color, results.Get(again).InputKind);
    }

    [TestMethod]
    [BothFormats]
    public async Task CallBatchAsync_OneRequestRefused_OthersStillRun(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        ObsBatchBuilder batch = [];
        BatchRef<GetVersionResponseData> before = batch.General.GetVersion();
        BatchRef<GetSceneItemListResponseData> refused = batch.SceneItems.GetSceneItemList(
            new(sceneName: Absent)
        );
        BatchRef<GetStatsResponseData> after = batch.General.GetStats();

        BatchResults results = await obs.Client.CallBatchAsync(
            batch,
            RequestBatchExecutionType.SerialRealtime,
            haltOnFailure: false,
            cancellationToken: Token
        );

        ObsRequestResult failure = Assert.ContainsSingle(results.GetFailures());
        Assert.AreEqual("GetSceneItemList", failure.RequestType);
        ObsWebSocketRequestException exception = Assert.ThrowsExactly<ObsWebSocketRequestException>(
            () =>
                results.Get(refused)
        );
        Assert.AreEqual(RequestStatusCode.ResourceNotFound, exception.StatusCode);
        Assert.IsFalse(results.TryGet(refused, out _));
        Assert.IsNotEmpty(results.Get(before).ObsVersion);
        Assert.IsGreaterThan(0, results.Get(after).ActiveFps);
    }

    [TestMethod]
    [BothFormats]
    public async Task CallBatchAsync_HaltOnFailure_SaysThatTheRestNeverRan(
        SerializationFormat format
    )
    {
        LiveScene obs = await ArrangeAsync(format);
        ObsBatchBuilder batch = [];
        BatchRef<GetVersionResponseData> before = batch.General.GetVersion();
        _ = batch.SceneItems.GetSceneItemList(new(sceneName: Absent));
        BatchRef<GetStatsResponseData> after = batch.General.GetStats();

        BatchResults results = await obs.Client.CallBatchAsync(
            batch,
            RequestBatchExecutionType.SerialRealtime,
            haltOnFailure: true,
            cancellationToken: Token
        );

        Assert.HasCount(2, results);
        Assert.IsNotEmpty(results.Get(before).ObsVersion);
        ObsWebSocketException exception = Assert.Throws<ObsWebSocketException>(() =>
            results.Get(after)
        );
        Assert.Contains("never ran", exception.Message);
    }

    // OBS runs a parallel batch in no order and mixes up which answer belongs to which request.
    [TestMethod]
    [BothFormats]
    public async Task CallBatchAsync_Parallel_GivesAVerdictAndNoAnswers(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        ObsBatchBuilder batch = [];
        BatchRef<GetVersionResponseData> version = batch.General.GetVersion();
        _ = batch.Inputs.SetInputMute(new(inputMuted: true, inputName: obs.Audio));
        _ = batch.Inputs.SetInputMute(new(inputMuted: true, inputName: Absent));

        BatchResults results = await obs.Client.CallBatchAsync(
            batch,
            RequestBatchExecutionType.Parallel,
            haltOnFailure: false,
            cancellationToken: Token
        );

        Assert.HasCount(3, results);
        Assert.IsFalse(results.AllSucceeded());
        _ = Assert.ContainsSingle(results.GetFailures());
#pragma warning disable OBSWS002 // The refusal is what the test is about.
        ObsWebSocketException exception = Assert.Throws<ObsWebSocketException>(() =>
            results.Get(version)
        );
        Assert.Contains("Parallel", exception.Message);
        Assert.IsFalse(results.TryGet(version, out _));
#pragma warning restore OBSWS002
    }

    [TestMethod]
    [BothFormats]
    public async Task CallBatchAsync_RequestsByName_CanBeRead(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        BatchResults results = await obs.Client.CallBatchAsync(
            [
                new ObsRequest("GetVersion"),
                ObsRequest.Create(
                    "GetSceneItemList",
                    new GetSceneItemListRequestData(sceneName: obs.Name)
                ),
            ],
            RequestBatchExecutionType.SerialRealtime,
            cancellationToken: Token
        );

        Assert.IsNotEmpty(results[0].ReadRequired<GetVersionResponseData>().ObsVersion);
        Assert.HasCount(3, results[1].ReadRequired<GetSceneItemListResponseData>().SceneItems);
    }

    [TestMethod]
    [BothFormats]
    public async Task SetInputMutesAsync_OneInputMissing_SetsTheOther(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        BatchResults results = await obs.Client.Inputs.SetInputMutesAsync(
            [(obs.Audio, true), (Absent, true)],
            Token
        );

        Assert.IsTrue(results[0].Status.Result);
        Assert.IsFalse(results[1].Status.Result);
        Assert.IsTrue((await obs.Client.Input(obs.Audio).GetMuteAsync(Token)).InputMuted);
        Assert.Contains(Absent, Assert.ContainsSingle(obs.TakeWarnings()));
    }
}
