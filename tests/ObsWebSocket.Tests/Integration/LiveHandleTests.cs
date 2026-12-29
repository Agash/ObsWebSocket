using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Handles against a running OBS.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveHandleTests(TestContext testContext) : LiveTest(testContext)
{
    private const string Absent = "obsws-test-absent";

    [TestMethod]
    [BothFormats]
    public async Task ResolveAsync_SceneRenamedAfterwards_StillReachesIt(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        SceneOperations byName = obs.Client.Scene(obs.Name);
        SceneOperations byUuid = await byName.ResolveAsync(Token);
        Assert.IsTrue(byUuid.Handle.IsResolved);

        await byUuid.SetNameAsync(LiveScene.NewName("renamed"), Token);
        try
        {
            Assert.HasCount(3, (await byUuid.GetItemListAsync(Token)).SceneItems);
            _ = await Assert.ThrowsExactlyAsync<ObsWebSocketRequestException>(() =>
                byName.GetItemListAsync(Token)
            );
        }
        finally
        {
            await byUuid.SetNameAsync(obs.Name, CancellationToken.None);
        }
    }

    [TestMethod]
    [BothFormats]
    public async Task ItemAsync_ByTheNameOfItsSource_FindsIt(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        SceneItemOperations item = await obs
            .Client.Scene(obs.Name)
            .ItemAsync(obs.Color, cancellationToken: Token);

        Assert.AreEqual(obs.ColorItem, item.Handle.SceneItemId);
        Assert.IsTrue((await item.GetEnabledAsync(Token)).SceneItemEnabled);
        Assert.HasCount(3, (await item.Scene.GetItemListAsync(Token)).SceneItems);
    }

    [TestMethod]
    [BothFormats]
    public async Task ResolveAsync_InputAndSource_AreTheSame(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        InputOperations input = await obs.Client.Input(obs.Color).ResolveAsync(Token);
        SourceOperations source = await obs.Client.Source(obs.Color).ResolveAsync(Token);
        GetSourceFilterResponseData filter = await input
            .AsSource()
            .Filter(obs.Filter)
            .GetAsync(Token);

        Assert.AreEqual(input.Handle.Uuid, source.Handle.Uuid);
        Assert.StartsWith("color_filter", filter.FilterKind);
    }

    [TestMethod]
    [BothFormats]
    public async Task ResolveAsync_Missing_ListsWhatThereIs(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        ObsWebSocketResourceNotFoundException scene =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(() =>
                obs.Client.Scene(Absent).ResolveAsync(Token).AsTask()
            );
        ObsWebSocketResourceNotFoundException input =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(() =>
                obs.Client.Input(Absent).ResolveAsync(Token).AsTask()
            );
        ObsWebSocketResourceNotFoundException item =
            await Assert.ThrowsExactlyAsync<ObsWebSocketResourceNotFoundException>(() =>
                obs.Client.Scene(obs.Name).ItemAsync(Absent, cancellationToken: Token).AsTask()
            );

        Assert.AreEqual(Absent, scene.RequestedName);
        Assert.Contains(obs.Name, scene.Available);
        Assert.Contains(obs.Color, input.Available);
        Assert.Contains(obs.Color, item.Available);
    }
}
