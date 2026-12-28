using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// The hand written group helpers, driven over the in-memory OBS. These wrap one or more requests
/// and sometimes wait for an event, which is the part that silently stops working.
/// </summary>
[TestClass]
public sealed class GroupHelperTests
{
    private const int TestTimeout = 30_000;

    private const string SceneList =
        """{"currentProgramSceneName":"Live","currentProgramSceneUuid":"p","currentPreviewSceneName":"Next","currentPreviewSceneUuid":"n","scenes":[{"sceneName":"Live","sceneUuid":"p","sceneIndex":0},{"sceneName":"Standby","sceneUuid":"s","sceneIndex":1}]}""";

    private static FakeObsServer ServerWithScenes()
    {
        FakeObsServer server = new();
        _ = server.Returns("GetSceneList", SceneList);
        return server;
    }

    #region Scenes

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SceneExistsAsync_Name_AnswersFromSceneList()
    {
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            ServerWithScenes(),
            cancellationToken: TestContext.CancellationToken
        );

        Assert.IsTrue(
            await fake.Client.Scenes.SceneExistsAsync("Standby", TestContext.CancellationToken)
        );
        Assert.IsFalse(
            await fake.Client.Scenes.SceneExistsAsync("Absent", TestContext.CancellationToken)
        );
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            fake.Client.Scenes.SceneExistsAsync("", TestContext.CancellationToken)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SwitchProgramSceneAsync_WithTransition_SetsTransitionFirst()
    {
        FakeObsServer server = ServerWithScenes();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.Scenes.SwitchProgramSceneAsync(
            "Standby",
            "Fade",
            TimeSpan.FromMilliseconds(300),
            TestContext.CancellationToken
        );

        Assert.AreSequenceEqual(
            new[]
            {
                "SetCurrentSceneTransition",
                "SetCurrentSceneTransitionDuration",
                "SetCurrentProgramScene",
            },
            server.Requests.ToList()
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SwitchPreviewSceneAsync_Scene_SendsPreviewRequest()
    {
        FakeObsServer server = ServerWithScenes();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.Scenes.SwitchPreviewSceneAsync("Standby", TestContext.CancellationToken);

        CollectionAssert.Contains(server.Requests.ToList(), "SetCurrentPreviewScene");
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SwitchProgramSceneAndWaitAsync_Confirmed_Returns()
    {
        FakeObsServer server = ServerWithScenes();
        _ = server.OnRequest("SetCurrentProgramScene", _ =>
        {
            server.RaiseEvent(
                "CurrentProgramSceneChanged",
                """{"sceneName":"Standby","sceneUuid":"s"}"""
            );
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.Scenes.SwitchProgramSceneAndWaitAsync(
            "Standby",
            cancellationToken: TestContext.CancellationToken
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SwitchPreviewSceneAndWaitAsync_Confirmed_Returns()
    {
        FakeObsServer server = ServerWithScenes();
        _ = server.OnRequest("SetCurrentPreviewScene", _ =>
        {
            server.RaiseEvent(
                "CurrentPreviewSceneChanged",
                """{"sceneName":"Standby","sceneUuid":"s"}"""
            );
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.Scenes.SwitchPreviewSceneAndWaitAsync(
            "Standby",
            cancellationToken: TestContext.CancellationToken
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SwitchProgramSceneAndWaitAsync_AlreadyActive_SendsNothing()
    {
        FakeObsServer server = ServerWithScenes();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        // OBS raises no event for a switch that changes nothing, so the wait would hang.
        await fake.Client.Scenes.SwitchProgramSceneAndWaitAsync(
            "Live",
            cancellationToken: TestContext.CancellationToken
        );

        Assert.DoesNotContain("SetCurrentProgramScene", server.Requests.ToList());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SwitchProgramSceneAndWaitAsync_NoConfirmation_ThrowsTimeout()
    {
        FakeObsServer server = ServerWithScenes();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketTimeoutException>(() =>
            fake.Client.Scenes.SwitchProgramSceneAndWaitAsync(
                "Standby",
                timeout: TimeSpan.FromMilliseconds(200),
                cancellationToken: TestContext.CancellationToken
            )
        );
    }

    #endregion

    #region Outputs, record and stream

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task IsVirtualCamActiveAsync_Active_ReturnsTrue()
    {
        FakeObsServer server = new();
        _ = server.Returns("GetVirtualCamStatus", """{"outputActive":true}""");

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.IsTrue(
            await fake.Client.Outputs.IsVirtualCamActiveAsync(TestContext.CancellationToken)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task OutputSettingsAsync_TypedHelpers_RoundTrip()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetOutputSettings",
            """{"outputSettings":{"path":"C:/clips","muxer_settings":"movflags=faststart"}}"""
        );
        JsonElement? sent = null;
        _ = server.OnRequest("SetOutputSettings", data =>
        {
            sent = data?.GetProperty("outputSettings");
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        FileOutputSettings read =
            await fake.Client.Outputs.GetOutputSettingsAsync<FileOutputSettings>(
                "adv_file_output",
                TestContext.CancellationToken
            );
        Assert.AreEqual("C:/clips", read.Path);

        await fake.Client.Outputs.SetOutputSettingsAsync(
            "adv_file_output",
            new FileOutputSettings { Path = "D:/clips" },
            TestContext.CancellationToken
        );
        Assert.IsNotNull(sent);
        Assert.AreEqual("D:/clips", sent.Value.GetProperty("path").GetString());
    }

    #endregion

    #region Inputs and filters

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SetInputTextAsync_Text_SendsTextSettings()
    {
        FakeObsServer server = new();
        JsonElement? sent = null;
        _ = server.OnRequest("SetInputSettings", data =>
        {
            sent = data?.GetProperty("inputSettings");
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.Inputs.SetInputTextAsync(
            "Caption",
            "on air",
            TestContext.CancellationToken
        );
        Assert.IsNotNull(sent);
        Assert.AreEqual("on air", sent.Value.GetProperty("text").GetString());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SetInputMutesAsync_Several_ReturnsOneResultEach()
    {
        FakeObsServer server = new();
        int call = 0;
        _ = server.OnRequest("SetInputMute", _ =>
            ++call == 2
                ? FakeObsServer.RequestOutcome.Failure((int)RequestStatusCode.ResourceNotFound)
                : FakeObsServer.RequestOutcome.Success()
        );

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        BatchResults results = await fake.Client.Inputs.SetInputMutesAsync(
            [("Mic", true), ("Desktop", false), ("Music", true)],
            TestContext.CancellationToken
        );

        Assert.HasCount(3, results);
        Assert.IsTrue(results[0].Status.Result);
        Assert.IsFalse(results[1].Status.Result);
        Assert.IsTrue(results[2].Status.Result);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SetInputMutesAsync_Empty_SendsNothing()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        BatchResults results = await fake.Client.Inputs.SetInputMutesAsync(
            [],
            TestContext.CancellationToken
        );

        Assert.IsEmpty(results);
        Assert.IsEmpty(server.Requests);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task InputSettingsAsync_TypedHelpers_RoundTrip()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetInputSettings",
            """{"inputSettings":{"url":"https://example.com","width":1920},"inputKind":"browser_source"}"""
        );
        _ = server.Returns(
            "GetInputDefaultSettings",
            """{"defaultInputSettings":{"url":"https://obsproject.com","width":800}}"""
        );
        JsonElement? sent = null;
        _ = server.OnRequest("SetInputSettings", data =>
        {
            sent = data?.GetProperty("inputSettings");
            return FakeObsServer.RequestOutcome.Success();
        });
        _ = server.Returns(
            "CreateInput",
            """{"inputUuid":"00000000-0000-0000-0000-0000000000ff","sceneItemId":3}"""
        );

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        BrowserSourceSettings read =
            await fake.Client.Inputs.GetInputSettingsAsync<BrowserSourceSettings>(
                "Web",
                TestContext.CancellationToken
            );
        Assert.AreEqual("https://example.com", read.Url);

        BrowserSourceSettings defaults =
            await fake.Client.Inputs.GetInputDefaultSettingsAsync<BrowserSourceSettings>(
                cancellationToken: TestContext.CancellationToken
            );
        Assert.AreEqual("https://obsproject.com", defaults.Url);

        await fake.Client.Inputs.SetInputSettingsAsync(
            "Web",
            new BrowserSourceSettings { Url = "https://example.net" },
            cancellationToken: TestContext.CancellationToken
        );
        Assert.IsNotNull(sent);
        Assert.AreEqual("https://example.net", sent.Value.GetProperty("url").GetString());

        CreateInputResponseData created = await fake.Client.Inputs.CreateInputAsync(
            "Live",
            "Web 2",
            new BrowserSourceSettings { Url = "https://example.org" },
            cancellationToken: TestContext.CancellationToken
        );
        Assert.AreEqual(3, created.SceneItemId);
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task FilterSettingsAsync_TypedHelpers_RoundTrip()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetSourceFilterDefaultSettings",
            """{"defaultFilterSettings":{"opacity":1.0}}"""
        );
        _ = server.Returns(
            "GetSourceFilter",
            """{"filterEnabled":true,"filterIndex":0,"filterKind":"color_filter_v2","filterSettings":{"opacity":0.5}}"""
        );
        JsonElement? sentSettings = null;
        _ = server.OnRequest("SetSourceFilterSettings", data =>
        {
            sentSettings = data?.GetProperty("filterSettings");
            return FakeObsServer.RequestOutcome.Success();
        });
        JsonElement? createdSettings = null;
        _ = server.OnRequest("CreateSourceFilter", data =>
        {
            createdSettings = data?.GetProperty("filterSettings");
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        ColorCorrectionFilterSettings read =
            await fake.Client.Filters.GetSourceFilterSettingsAsync<ColorCorrectionFilterSettings>(
                "Cam",
                "Grade",
                TestContext.CancellationToken
            );
        Assert.AreEqual(0.5, read.Opacity);

        ColorCorrectionFilterSettings defaults =
            await fake.Client.Filters.GetSourceFilterDefaultSettingsAsync<ColorCorrectionFilterSettings>(
                cancellationToken: TestContext.CancellationToken
            );
        Assert.AreEqual(1.0, defaults.Opacity);

        await fake.Client.Filters.SetSourceFilterSettingsAsync(
            "Cam",
            "Grade",
            new ColorCorrectionFilterSettings { Opacity = 0.25 },
            cancellationToken: TestContext.CancellationToken
        );
        Assert.IsNotNull(sentSettings);
        Assert.AreEqual(0.25, sentSettings.Value.GetProperty("opacity").GetDouble());

        await fake.Client.Filters.CreateSourceFilterAsync(
            "Cam",
            "Grade 2",
            new ColorCorrectionFilterSettings { Opacity = 0.75 },
            TestContext.CancellationToken
        );
        Assert.IsNotNull(createdSettings);
        Assert.AreEqual(0.75, createdSettings.Value.GetProperty("opacity").GetDouble());
    }

    #endregion

    #region Config, transitions, general and sources

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task EnsureActiveAsync_AlreadyActive_SwitchesOnlyWhenNeeded()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetSceneCollectionList",
            """{"currentSceneCollectionName":"Show","sceneCollections":["Show","Other"]}"""
        );
        _ = server.Returns(
            "GetProfileList",
            """{"currentProfileName":"Stream","profiles":["Stream","Local"]}"""
        );

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.IsTrue(
            await fake.Client.Config.EnsureSceneCollectionActiveAsync(
                "Show",
                TestContext.CancellationToken
            )
        );
        Assert.IsTrue(
            await fake.Client.Config.EnsureProfileActiveAsync(
                "Stream",
                TestContext.CancellationToken
            )
        );
        Assert.DoesNotContain("SetCurrentSceneCollection", server.Requests.ToList());
        Assert.DoesNotContain("SetCurrentProfile", server.Requests.ToList());

        Assert.IsTrue(
            await fake.Client.Config.EnsureSceneCollectionActiveAsync(
                "Other",
                TestContext.CancellationToken
            )
        );
        Assert.IsTrue(
            await fake.Client.Config.EnsureProfileActiveAsync(
                "Local",
                TestContext.CancellationToken
            )
        );
        CollectionAssert.Contains(server.Requests.ToList(), "SetCurrentSceneCollection");
        CollectionAssert.Contains(server.Requests.ToList(), "SetCurrentProfile");
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task EnsureActiveAsync_UnknownName_ReturnsFalse()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetSceneCollectionList",
            """{"currentSceneCollectionName":"Show","sceneCollections":["Show"]}"""
        );
        _ = server.Returns(
            "GetProfileList",
            """{"currentProfileName":"Stream","profiles":["Stream"]}"""
        );

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.IsFalse(
            await fake.Client.Config.EnsureSceneCollectionActiveAsync(
                "Absent",
                TestContext.CancellationToken
            )
        );
        Assert.IsFalse(
            await fake.Client.Config.EnsureProfileActiveAsync(
                "Absent",
                TestContext.CancellationToken
            )
        );
        Assert.DoesNotContain("SetCurrentSceneCollection", server.Requests.ToList());
        Assert.DoesNotContain("SetCurrentProfile", server.Requests.ToList());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task StreamServiceSettingsAsync_TypedHelpers_RoundTrip()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetStreamServiceSettings",
            """{"streamServiceType":"rtmp_common","streamServiceSettings":{"server":"auto","key":"live_1"}}"""
        );
        JsonElement? sent = null;
        _ = server.OnRequest("SetStreamServiceSettings", data =>
        {
            sent = data?.GetProperty("streamServiceSettings");
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        RtmpCommonStreamServiceSettings read =
            await fake.Client.Config.GetStreamServiceSettingsAsync<RtmpCommonStreamServiceSettings>(
                TestContext.CancellationToken
            );
        Assert.AreEqual("live_1", read.Key);

        await fake.Client.Config.SetStreamServiceSettingsAsync(
            new RtmpCommonStreamServiceSettings { Server = "auto", Key = "live_2" },
            TestContext.CancellationToken
        );
        Assert.IsNotNull(sent);
        Assert.AreEqual("live_2", sent.Value.GetProperty("key").GetString());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task TransitionSettingsAsync_TypedHelpers_RoundTrip()
    {
        FakeObsServer server = new();
        _ = server.Returns(
            "GetCurrentSceneTransition",
            """{"transitionName":"Swipe","transitionUuid":"t","transitionKind":"swipe_transition","transitionFixed":false,"transitionConfigurable":true,"transitionSettings":{"direction":"left"}}"""
        );
        JsonElement? sent = null;
        _ = server.OnRequest("SetCurrentSceneTransitionSettings", data =>
        {
            sent = data?.GetProperty("transitionSettings");
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        SwipeTransitionSettings? read =
            await fake.Client.Transitions.GetCurrentSceneTransitionSettingsAsync<SwipeTransitionSettings>(
                TestContext.CancellationToken
            );
        Assert.IsNotNull(read);
        Assert.AreEqual(TransitionDirection.Left, read.Direction);

        await fake.Client.Transitions.SetCurrentSceneTransitionSettingsAsync(
            new SwipeTransitionSettings { Direction = TransitionDirection.Right },
            cancellationToken: TestContext.CancellationToken
        );
        Assert.IsNotNull(sent);
        Assert.AreEqual("right", sent.Value.GetProperty("direction").GetString());
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task TriggerHotkeyAsync_Name_SendsCanonicalName()
    {
        FakeObsServer server = new();
        string? name = null;
        _ = server.OnRequest("TriggerHotkeyByName", data =>
        {
            name = data?.GetProperty("hotkeyName").GetString();
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.General.TriggerHotkeyAsync(
            "OBSBasic.StartStreaming",
            TestContext.CancellationToken
        );

        Assert.AreEqual("OBSBasic.StartStreaming", name);
        _ = await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            fake.Client.General.TriggerHotkeyAsync("", TestContext.CancellationToken)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SourceExistsAsync_Name_ChecksInputsScenesAndGroups()
    {
        FakeObsServer server = ServerWithScenes();
        _ = server.Returns(
            "GetInputList",
            """{"inputs":[{"inputName":"Mic","inputUuid":"i","inputKind":"wasapi_input_capture","unversionedInputKind":"wasapi_input_capture"}]}"""
        );
        _ = server.Returns("GetGroupList", """{"groups":["Band"]}""");

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.IsTrue(
            await fake.Client.Sources.SourceExistsAsync("Mic", TestContext.CancellationToken),
            "an input counts"
        );
        Assert.IsTrue(
            await fake.Client.Sources.SourceExistsAsync("Live", TestContext.CancellationToken),
            "a scene counts too"
        );
        Assert.IsTrue(
            await fake.Client.Sources.SourceExistsAsync("Band", TestContext.CancellationToken),
            "and so does a group"
        );
        Assert.IsFalse(
            await fake.Client.Sources.SourceExistsAsync("Absent", TestContext.CancellationToken)
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task GetSourceScreenshotBytesAsync_DataUri_ReturnsDecodedBytes()
    {
        byte[] image = [1, 2, 3, 4];
        string encoded = "data:image/png;base64," + Convert.ToBase64String(image);
        FakeObsServer server = new();
        _ = server.Returns("GetSourceScreenshot", $$"""{"imageData":"{{encoded}}"}""");

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreSequenceEqual(
            image,
            await fake.Client.Sources.GetSourceScreenshotBytesAsync(
                "Cam",
                cancellationToken: TestContext.CancellationToken
            )
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task GetSourceScreenshotBytesAsync_UnknownSource_Throws()
    {
        FakeObsServer server = new();
        _ = server.Fails("GetSourceScreenshot", (int)RequestStatusCode.ResourceNotFound);

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
            fake.Client.Sources.GetSourceScreenshotBytesAsync(
                "Absent",
                cancellationToken: TestContext.CancellationToken
            )
        );
    }

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task SaveSourceScreenshotToFileAsync_Path_SendsPath()
    {
        string path = Path.Combine(Path.GetTempPath(), $"obsws-{Guid.NewGuid():N}.png");
        FakeObsServer server = new();
        string? requestedPath = null;
        _ = server.OnRequest("SaveSourceScreenshot", data =>
        {
            requestedPath = data?.GetProperty("imageFilePath").GetString();
            return FakeObsServer.RequestOutcome.Success();
        });

        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );

        await fake.Client.Sources.SaveSourceScreenshotToFileAsync(
            "Cam",
            path,
            cancellationToken: TestContext.CancellationToken
        );

        Assert.AreEqual(path, requestedPath);
    }

    #endregion

    #region Not connected

    [TestMethod]
    [Timeout(TestTimeout, CooperativeCancellation = true)]
    public async Task Helpers_NotConnected_Throw()
    {
        await using var fake = FakeObsClient.Build(new FakeObsServer());
        ObsWebSocketClient client = fake.Client;

        await AssertRefusedAsync(() =>
            client.Scenes.SceneExistsAsync("Live", TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Scenes.SwitchProgramSceneAsync(
                "Live",
                cancellationToken: TestContext.CancellationToken
            )
        );
        await AssertRefusedAsync(() =>
            client.Sources.SourceExistsAsync("Cam", TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Inputs.SetInputTextAsync("Caption", "x", TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Inputs.SetInputMutesAsync([("Mic", true)], TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.General.TriggerHotkeyAsync(
                "OBSBasic.StartStreaming",
                TestContext.CancellationToken
            )
        );
        await AssertRefusedAsync(() =>
            client.Record.IsRecordActiveAsync(TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Stream.IsStreamActiveAsync(TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Outputs.IsVirtualCamActiveAsync(TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Config.EnsureProfileActiveAsync("Stream", TestContext.CancellationToken)
        );
        await AssertRefusedAsync(() =>
            client.Config.EnsureSceneCollectionActiveAsync("Show", TestContext.CancellationToken)
        );
    }

    private static async Task AssertRefusedAsync(Func<Task> call) =>
        _ = await Assert.ThrowsExactlyAsync<ObsWebSocketNotConnectedException>(call);

    public TestContext TestContext { get; set; }

    #endregion
}
