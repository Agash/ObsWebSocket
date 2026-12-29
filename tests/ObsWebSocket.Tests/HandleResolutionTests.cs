using ObsWebSocket.Core;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// Turning names into uuids. A wrong answer here addresses the wrong scene or source, so each
/// kind is checked for the found case, the missing case and its listing of what does exist.
/// </summary>
[TestClass]
public sealed class HandleResolutionTests
{
    private const int TestTimeout = 30_000;

    private const string SceneUuid = "11111111-1111-1111-1111-111111111111";
    private const string InputUuid = "22222222-2222-2222-2222-222222222222";
    private const string CanvasUuid = "33333333-3333-3333-3333-333333333333";

    public TestContext TestContext { get; set; }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_KnownName_ReturnsUuid()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            Server(),
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;

        Assert.AreEqual(
            SceneUuid,
            (
                await client.Scenes.ResolveAsync(
                    SceneHandle.FromName("Live"),
                    TestContext.CancellationToken
                )
            ).Uuid
        );
        Assert.AreEqual(
            InputUuid,
            (
                await client.Inputs.ResolveAsync(
                    InputHandle.FromName("Mic"),
                    TestContext.CancellationToken
                )
            ).Uuid
        );
        Assert.AreEqual(
            CanvasUuid,
            (
                await client.Canvases.ResolveAsync(
                    CanvasHandle.FromName("Vertical"),
                    TestContext.CancellationToken
                )
            ).Uuid
        );
        Assert.AreEqual(
            InputUuid,
            (
                await client.Sources.ResolveAsync(
                    SourceHandle.FromName("Mic"),
                    TestContext.CancellationToken
                )
            ).Uuid
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_SourceIsScene_ChecksInputsThenScenes()
    {
        FakeObsServer server = Server();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        SourceHandle resolved = await fake.Client.Sources.ResolveAsync(
            SourceHandle.FromName("Live"),
            TestContext.CancellationToken
        );

        Assert.AreEqual(SceneUuid, resolved.Uuid);
        Assert.AreSequenceEqual(["GetInputList", "GetSceneList"], server.Requests.ToList());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_AlreadyResolved_SendsNothing()
    {
        FakeObsServer server = Server();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;

        var scene = SceneHandle.FromUuid(SceneUuid);
        var input = InputHandle.FromUuid(InputUuid);
        var source = SourceHandle.FromUuid(InputUuid);
        var canvas = CanvasHandle.FromUuid(CanvasUuid);

        Assert.AreSame(
            scene,
            await client.Scenes.ResolveAsync(scene, TestContext.CancellationToken)
        );
        Assert.AreSame(
            input,
            await client.Inputs.ResolveAsync(input, TestContext.CancellationToken)
        );
        Assert.AreSame(
            source,
            await client.Sources.ResolveAsync(source, TestContext.CancellationToken)
        );
        Assert.AreSame(
            canvas,
            await client.Canvases.ResolveAsync(canvas, TestContext.CancellationToken)
        );
        Assert.AreSame(
            CanvasHandle.Main,
            await client.Canvases.ResolveAsync(CanvasHandle.Main, TestContext.CancellationToken)
        );

        Assert.IsEmpty(server.Requests, "nothing needed looking up");
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_UnknownName_ThrowsListingAvailable()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            Server(),
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;

        ObsWebSocketResourceNotFoundException scene =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(async () =>
                await client.Scenes.ResolveAsync(
                    SceneHandle.FromName("Absent"),
                    TestContext.CancellationToken
                )
            );
        Assert.AreEqual("scene", scene.Kind);
        Assert.AreEqual("Absent", scene.RequestedName);
        Assert.AreSequenceEqual(["Live"], scene.Available.ToList());

        ObsWebSocketResourceNotFoundException input =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(async () =>
                await client.Inputs.ResolveAsync(
                    InputHandle.FromName("Absent"),
                    TestContext.CancellationToken
                )
            );
        Assert.AreSequenceEqual(["Mic"], input.Available.ToList());

        ObsWebSocketResourceNotFoundException canvas =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(async () =>
                await client.Canvases.ResolveAsync(
                    CanvasHandle.FromName("Absent"),
                    TestContext.CancellationToken
                )
            );
        Assert.AreSequenceEqual(["Vertical"], canvas.Available.ToList());

        ObsWebSocketResourceNotFoundException source =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(async () =>
                await client.Sources.ResolveAsync(
                    SourceHandle.FromName("Absent"),
                    TestContext.CancellationToken
                )
            );
        Assert.AreSequenceEqual(
            ["Mic", "Live"],
            source.Available.ToList(),
            Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_KnownSceneItem_ReturnsId()
    {
        FakeObsServer server = Server();
        _ = server.Returns("GetSceneItemId", """{"sceneItemId":7}""");
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        SceneItemHandle item = await fake.Client.SceneItems.ResolveAsync(
            SceneHandle.FromName("Live").Item("Mic"),
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(7, item.SceneItemId);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_UnknownSceneItem_ThrowsListingSceneSources()
    {
        FakeObsServer server = Server();
        _ = server.Fails("GetSceneItemId", (int)RequestStatusCode.ResourceNotFound);
        _ = server.Returns(
            "GetSceneItemList",
            """{"sceneItems":[{"sourceName":"Mic","sceneItemId":1,"sceneItemIndex":0,"sourceType":"OBS_SOURCE_TYPE_INPUT","sourceUuid":"u","sceneItemEnabled":true,"sceneItemLocked":false,"sceneItemBlendMode":"OBS_BLEND_NORMAL","sceneItemTransform":{"positionX":0,"positionY":0,"rotation":0,"scaleX":1,"scaleY":1,"width":0,"height":0,"sourceWidth":0,"sourceHeight":0,"alignment":5,"boundsType":"OBS_BOUNDS_NONE","boundsAlignment":0,"boundsWidth":0,"boundsHeight":0,"cropLeft":0,"cropTop":0,"cropRight":0,"cropBottom":0},"isGroup":null,"inputKind":null}]}"""
        );
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ObsWebSocketResourceNotFoundException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(async () =>
                await fake.Client.SceneItems.ResolveAsync(
                    SceneHandle.FromName("Live").Item("Camera"),
                    cancellationToken: TestContext.CancellationToken
                )
            );

        Assert.AreEqual("Camera", error.RequestedName);
        Assert.AreSequenceEqual(["Mic"], error.Available.ToList());
        Assert.IsInstanceOfType<ObsWebSocketRequestException>(error.InnerException);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_UnknownSceneItemAndScene_ThrowsForItem()
    {
        FakeObsServer server = Server();
        _ = server.Fails("GetSceneItemId", (int)RequestStatusCode.ResourceNotFound);
        _ = server.Fails("GetSceneItemList", (int)RequestStatusCode.ResourceNotFound);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ObsWebSocketResourceNotFoundException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(async () =>
                await fake.Client.SceneItems.ResolveAsync(
                    SceneHandle.FromName("Gone").Item("Camera"),
                    cancellationToken: TestContext.CancellationToken
                )
            );

        Assert.AreEqual("Camera", error.RequestedName);
        Assert.IsEmpty(error.Available);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_SceneItemOtherFailure_ThrowsRequestException()
    {
        FakeObsServer server = Server();
        _ = server.Fails("GetSceneItemId", (int)RequestStatusCode.InvalidResourceState);
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ObsWebSocketRequestException error =
            await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(async () =>
                await fake.Client.SceneItems.ResolveAsync(
                    SceneHandle.FromName("Live").Item("Mic"),
                    cancellationToken: TestContext.CancellationToken
                )
            );

        Assert.AreEqual(RequestStatusCode.InvalidResourceState, error.StatusCode);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task ResolveAsync_Null_Throws()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            Server(),
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;

        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () =>
            await client.Scenes.ResolveAsync(null!, TestContext.CancellationToken)
        );
        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () =>
            await client.Inputs.ResolveAsync(null!, TestContext.CancellationToken)
        );
        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () =>
            await client.Canvases.ResolveAsync(null!, TestContext.CancellationToken)
        );
        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () =>
            await client.Sources.ResolveAsync(null!, TestContext.CancellationToken)
        );
        // ! The missing argument is what the test is about.
        _ = await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () =>
            await client.SceneItems.ResolveAsync(
                null!,
                cancellationToken: TestContext.CancellationToken
            )
        );
    }

    private static FakeObsServer Server()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetSceneList",
            $$"""{"currentProgramSceneName":"Live","currentProgramSceneUuid":"{{SceneUuid}}","scenes":[{"sceneName":"Live","sceneUuid":"{{SceneUuid}}","sceneIndex":0}]}"""
        );
        _ = server.Returns(
            "GetInputList",
            $$"""{"inputs":[{"inputName":"Mic","inputUuid":"{{InputUuid}}","inputKind":"wasapi_input_capture","unversionedInputKind":"wasapi_input_capture"}]}"""
        );
        _ = server.Returns(
            "GetCanvasList",
            $$$"""{"canvases":[{"canvasName":"Vertical","canvasUuid":"{{{CanvasUuid}}}","canvasFlags":{"MAIN":false,"ACTIVATE":true,"MIX_AUDIO":false,"SCENE_REF":false,"EPHEMERAL":false},"canvasVideoSettings":{"fpsNumerator":30,"fpsDenominator":1,"baseWidth":1080,"baseHeight":1920,"outputWidth":1080,"outputHeight":1920}}]}"""
        );
        return server;
    }
}
