using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Requests;

namespace ObsWebSocket.Tests;

/// <summary>
/// Covers the typed batch builder, which exists so a request type string can never be paired
/// with the wrong payload record.
/// </summary>
[TestClass]
public sealed class ObsBatchBuilderTests
{
    [TestMethod]
    public void Builder_TypedAdd_PairsRequestTypeWithPayload()
    {
        ObsBatchBuilder builder = [];
        _ = builder.General.GetVersion();
        _ = builder.Scenes.SetCurrentProgramScene(
            new SetCurrentProgramSceneRequestData(sceneName: "Intro")
        );
        _ = builder.General.Sleep(new SleepRequestData(sleepMillis: 100));

        IReadOnlyList<ObsRequest> items = builder;

        Assert.HasCount(3, items);

        Assert.AreEqual("GetVersion", items[0].RequestType);
        Assert.IsNull(items[0].Data, "requests without fields carry no payload");

        Assert.AreEqual("SetCurrentProgramScene", items[1].RequestType);
        Assert.IsInstanceOfType<ProtocolRequestData<SetCurrentProgramSceneRequestData>>(
            items[1].Data
        );

        Assert.AreEqual("Sleep", items[2].RequestType);
        Assert.IsInstanceOfType<ProtocolRequestData<SleepRequestData>>(items[2].Data);
    }

    [TestMethod]
    public void Builder_SeveralAdds_ReturnsReferencesInOrder()
    {
        ObsBatchBuilder builder = [];
        BatchRef<GetVersionResponseData> version = builder.General.GetVersion();
        BatchRef<GetStatsResponseData> stats = builder.General.GetStats();
        BatchRef<GetSceneListResponseData> scenes = builder.Scenes.GetSceneList(
            new GetSceneListRequestData()
        );

        Assert.AreEqual(0, version.Index);
        Assert.AreEqual(1, stats.Index);
        Assert.AreEqual(2, scenes.Index);

        Assert.AreSequenceEqual(
            new[] { "GetVersion", "GetStats", "GetSceneList" },
            builder.Select(i => i.RequestType).ToArray()
        );
    }

    [TestMethod]
    public void Builder_RepeatedRequestType_YieldsDistinctReferences()
    {
        ObsBatchBuilder builder = [];
        BatchRef<GetSceneItemListResponseData> first = builder.SceneItems.GetSceneItemList(
            new GetSceneItemListRequestData(sceneName: "Intro")
        );
        BatchRef<GetSceneItemListResponseData> second = builder.SceneItems.GetSceneItemList(
            new GetSceneItemListRequestData(sceneName: "Outro")
        );

        Assert.AreNotEqual(first, second);
        Assert.AreEqual(0, first.Index);
        Assert.AreEqual(1, second.Index);
    }

    [TestMethod]
    public void Add_RawRequest_IsAccepted()
    {
        using var doc = JsonDocument.Parse("""{"inputName":"Mic"}""");

        ObsBatchBuilder builder = [];
        _ = builder.Add("GetStats");
        _ = builder.Add("SetInputSettings", doc.RootElement.Clone());

        IReadOnlyList<ObsRequest> items = builder;
        Assert.AreEqual("GetStats", items[0].RequestType);
        Assert.IsNull(items[0].Data);
        Assert.AreEqual("SetInputSettings", items[1].RequestType);
        Assert.IsInstanceOfType<JsonRequestData>(items[1].Data);
    }

    [TestMethod]
    public void TypedMethod_WithNullPayload_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new ObsBatchBuilder().Scenes.SetCurrentProgramScene(null!)
        );
}

/// <summary>
/// Covers the typed enums generated for string-valued protocol enums, and their conversion
/// back to the wire strings OBS expects.
/// </summary>
[TestClass]
public sealed class ProtocolEnumTests
{
    [TestMethod]
    public void OutputState_WireValue_RoundTrips()
    {
        foreach (OutputState value in Enum.GetValues<OutputState>())
        {
            string wire = value.ToWireValue();
            Assert.AreEqual(
                value,
                OutputStateExtensions.FromWireValue(wire),
                $"round trip for {value}"
            );
        }
    }

    [TestMethod]
    public void MediaInputAction_WireValue_RoundTrips()
    {
        foreach (MediaInputAction value in Enum.GetValues<MediaInputAction>())
        {
            string wire = value.ToWireValue();
            Assert.AreEqual(
                value,
                MediaInputActionExtensions.FromWireValue(wire),
                $"round trip for {value}"
            );
        }
    }

    [TestMethod]
    public void ToWireValue_EveryMember_MatchesProtocolConstant()
    {
        Assert.AreEqual(
            ObsOutputState.OBS_WEBSOCKET_OUTPUT_STARTED,
            OutputState.Started.ToWireValue()
        );
        Assert.AreEqual(
            ObsMediaInputAction.OBS_WEBSOCKET_MEDIA_INPUT_ACTION_PLAY,
            MediaInputAction.Play.ToWireValue()
        );
    }

    [TestMethod]
    public void FromWireValue_WithUnknownOrNullInput_ReturnsNull()
    {
        Assert.IsNull(OutputStateExtensions.FromWireValue("OBS_WEBSOCKET_OUTPUT_NOT_A_STATE"));
        Assert.IsNull(OutputStateExtensions.FromWireValue(value: null));
        Assert.IsNull(MediaInputActionExtensions.FromWireValue("nonsense"));
    }

    [TestMethod]
    public void ProtocolConstants_InSwitch_UsableAsPatterns()
    {
        // These are const rather than static readonly, which is what lets them appear as
        // constant patterns in a switch. This would not compile against static readonly.
        static bool IsRunning(string wire) =>
            wire switch
            {
                ObsOutputState.OBS_WEBSOCKET_OUTPUT_STARTED => true,
                ObsOutputState.OBS_WEBSOCKET_OUTPUT_RECONNECTED => true,
                _ => false,
            };

        Assert.IsTrue(IsRunning(OutputState.Started.ToWireValue()));
        Assert.IsFalse(IsRunning(OutputState.Stopped.ToWireValue()));
    }
}
