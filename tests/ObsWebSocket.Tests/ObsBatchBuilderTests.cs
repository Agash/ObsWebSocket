using System.Text.Json;
using ObsWebSocket.Core;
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

        ObsRequest[] items = [.. builder];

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
            ["GetVersion", "GetStats", "GetSceneList"],
            [.. builder.Select(i => i.RequestType)]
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

        ObsRequest[] items = [.. builder];
        Assert.AreEqual("GetStats", items[0].RequestType);
        Assert.IsNull(items[0].Data);
        Assert.AreEqual("SetInputSettings", items[1].RequestType);
        Assert.IsInstanceOfType<JsonRequestData>(items[1].Data);
    }

    [TestMethod]
    public void TypedMethod_WithNullPayload_Throws()
    {
        // ! The missing argument is what the test is about.
        _ = Assert.ThrowsExactly<ArgumentNullException>(() =>
            new ObsBatchBuilder().Scenes.SetCurrentProgramScene(null!)
        );
    }
}
