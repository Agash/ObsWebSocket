using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Common;

namespace ObsWebSocket.Tests.Integration;

/// <summary>The events of a running OBS, in each way to receive them.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveEventTests(TestContext testContext) : LiveTest(testContext)
{
    [TestMethod]
    [BothFormats]
    public async Task Event_WithAHandler_IsRaised(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        TaskCompletionSource<string> created = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        obs.Client.Scenes.SceneCreated += OnCreated;
        string name = LiveScene.NewName("handler");

        _ = await obs.Client.Scenes.CreateSceneAsync(new(name), Token);

        try
        {
            Assert.AreEqual(name, await created.Task.WaitAsync(Soon, TimeProvider.System, Token));
        }
        finally
        {
            obs.Client.Scenes.SceneCreated -= OnCreated;
            await obs.Client.Scene(name).RemoveAsync(CancellationToken.None);
        }

        void OnCreated(object? sender, SceneCreatedEventArgs e) =>
            _ = created.TrySetResult(e.EventData.SceneName);
    }

    [TestMethod]
    [BothFormats]
    public async Task EventStream_SeveralEvents_ArriveInOrder(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        await using IAsyncEnumerator<SceneItemEnableStateChangedEventArgs> changes = obs
            .Client.SceneItems.SceneItemEnableStateChangedStream(cancellationToken: Token)
            .GetAsyncEnumerator(Token);
        ValueTask<bool> next = changes.MoveNextAsync();
        SceneItemOperations item = obs.Client.Scene(obs.Name).Item(obs.ColorItem);

        await item.SetEnabledAsync(sceneItemEnabled: false, Token);
        await item.SetEnabledAsync(sceneItemEnabled: true, Token);

        Assert.IsTrue(await next);
        Assert.IsFalse(changes.Current.EventData.SceneItemEnabled);
        Assert.IsTrue(await changes.MoveNextAsync());
        Assert.IsTrue(changes.Current.EventData.SceneItemEnabled);
    }

    // A slow reader loses the oldest events and never holds up the connection.
    [TestMethod]
    [BothFormats]
    public async Task EventStream_ReaderFallsBehind_KeepsTheNewest(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        await using IAsyncEnumerator<SceneItemTransformChangedEventArgs> changes = obs
            .Client.SceneItems.SceneItemTransformChangedStream(
                capacity: 1,
                cancellationToken: Token
            )
            .GetAsyncEnumerator(Token);
        await obs.Client.ReidentifyAsync(
            EventSubscription.All | EventSubscription.SceneItemTransformChanged,
            cancellationToken: Token
        );
        ValueTask<bool> next = changes.MoveNextAsync();
        SceneItemOperations item = obs.Client.Scene(obs.Name).Item(obs.ColorItem);

        for (int position = 1; position <= 5; position++)
        {
            _ = await obs.Client.SendAndWaitForEventAsync<SceneItemTransformChangedEventArgs>(
                cancel => item.SetTransformAsync(new() { PositionX = position }, cancel),
                changed => changed.EventData.SceneItemTransform.PositionX.Equals(position),
                Soon,
                Token
            );
        }

        Assert.IsTrue(await next);
        Assert.IsTrue(await changes.MoveNextAsync());
        Assert.AreEqual(5, changes.Current.EventData.SceneItemTransform.PositionX);
    }

    [TestMethod]
    [BothFormats]
    public async Task SceneItemListReindexed_ItemMoved_CarriesTheOrder(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        SceneItemListReindexedEventArgs reindexed =
            await obs.Client.SendAndWaitForEventAsync<SceneItemListReindexedEventArgs>(
                cancel => obs.Client.Scene(obs.Name).Item(obs.ColorItem).SetIndexAsync(2, cancel),
                e => e.EventData.SceneName == obs.Name,
                Soon,
                Token
            );

        ObsSceneItemOrder moved = reindexed.EventData.SceneItems.Single(item =>
            item.SceneItemId == obs.ColorItem
        );
        Assert.AreEqual(2, moved.SceneItemIndex);
    }

    // OBS measures only the inputs of the program.
    [TestMethod]
    [BothFormats]
    public async Task InputVolumeMeters_SubscribedLater_CarryTheLevels(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        await obs.PlayMediaAsync(Token);

        InputVolumeMetersEventArgs meters =
            await obs.Client.SendAndWaitForEventAsync<InputVolumeMetersEventArgs>(
                cancel =>
                    obs.Client.ReidentifyAsync(
                        EventSubscription.InputVolumeMeters,
                        cancellationToken: cancel
                    ),
                e =>
                    e.EventData.Inputs.Any(input =>
                        input.InputName == obs.Media && input.InputLevelsMul.Count > 0
                    ),
                Soon,
                Token
            );

        Assert.AreEqual(EventSubscription.InputVolumeMeters, obs.Client.CurrentEventSubscriptions);
        foreach (ObsInputVolumeMeter input in meters.EventData.Inputs)
        {
            Assert.IsTrue(Guid.TryParse(input.InputUuid, out _));
            Assert.IsTrue(input.InputLevelsMul.All(channel => channel.Count == 3));
        }
    }
}
