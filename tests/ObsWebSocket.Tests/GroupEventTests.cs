using ObsWebSocket.Core;
using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>
/// The category groups are structs the property hands out fresh on every access, so subscribing
/// through one has to reach the client's own delegate list rather than a temporary. Removal
/// matters most: a remove that silently did nothing would leak every handler.
/// </summary>
[TestClass]
public sealed class GroupEventTests
{
    [TestMethod]
    public async Task GroupEvent_AddedAndRemovedThroughEither_SharesOneList()
    {
        FakeObsServer server = new();
        await using FakeObsClient fake = await FakeObsClient.ConnectAsync(
            server,
            cancellationToken: TestContext.CancellationToken
        );
        ObsWebSocketClient client = fake.Client;
        int raised = 0;
        void Handler(object? sender, CurrentProgramSceneChangedEventArgs e) => raised++;

        client.Scenes.CurrentProgramSceneChanged += Handler;
        await RaiseAsync();
        Assert.AreEqual(1, raised);

        client.CurrentProgramSceneChanged -= Handler;
        await RaiseAsync();
        Assert.AreEqual(1, raised);

        client.CurrentProgramSceneChanged += Handler;
        await RaiseAsync();
        client.Scenes.CurrentProgramSceneChanged -= Handler;
        await RaiseAsync();
        Assert.AreEqual(2, raised);

        async Task RaiseAsync()
        {
            Task<CurrentProgramSceneChangedEventArgs> arrived =
                client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
                    TestContext.CancellationToken
                );
            server.RaiseEvent(
                "CurrentProgramSceneChanged",
                """{"sceneName":"A","sceneUuid":"a"}"""
            );
            _ = await arrived;
        }
    }

    [TestMethod]
    public void CategoryGroups_Every_CarriesItsEvents()
    {
        // A caller never has to know which events sit on the client and which on a group.
        Assert.IsNotNull(typeof(ScenesGroup).GetEvent(nameof(ObsWebSocketClient.SceneCreated)));
        Assert.IsNotNull(typeof(InputsGroup).GetEvent(nameof(ObsWebSocketClient.InputCreated)));
        Assert.IsNotNull(
            typeof(OutputsGroup).GetEvent(nameof(ObsWebSocketClient.StreamStateChanged))
        );
        Assert.IsNotNull(
            typeof(SceneItemsGroup).GetEvent(nameof(ObsWebSocketClient.SceneItemCreated))
        );
        Assert.IsNotNull(
            typeof(UiGroup).GetEvent(nameof(ObsWebSocketClient.StudioModeStateChanged))
        );
    }

    public TestContext TestContext { get; set; }
}
