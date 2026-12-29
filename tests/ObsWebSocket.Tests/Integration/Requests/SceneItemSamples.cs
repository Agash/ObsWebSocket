using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about the items of a scene.</summary>
internal static class SceneItemSamples
{
    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetSceneItemList", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemListAsync(new(sceneName: obs.Name), token)
        ),
        new("GetGroupSceneItemList", async (obs, token) =>
        {
            // No request makes a group, so there is one only when the scene collection has it.
            GetGroupListResponseData groups = await obs.Client.Scenes.GetGroupListAsync(token);
            _ = await obs.Client.SceneItems.GetGroupSceneItemListAsync(
                new(sceneName: groups.Groups is [var first, ..] ? first : "obsws-test-absent"),
                token
            );
        }) { Refusals = [RequestStatusCode.ResourceNotFound] },
        new("GetSceneItemId", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemIdAsync(new(obs.Color, sceneName: obs.Name), token)
        ),
        new("GetSceneItemSource", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemSourceAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        ),
        new("CreateSceneItem", CreateAndRemoveAsync),
        new("RemoveSceneItem", CreateAndRemoveAsync),
        new("DuplicateSceneItem", async (obs, token) =>
        {
            DuplicateSceneItemResponseData copy =
                await obs.Client.SceneItems.DuplicateSceneItemAsync(
                    new(obs.ColorItem, sceneName: obs.Name),
                    token
                );
            await obs.Client.Scene(obs.Name).Item(copy.SceneItemId).RemoveAsync(token);
        }),
        new("GetSceneItemTransform", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemTransformAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        ),
        new("SetSceneItemTransform", (obs, token) =>
            obs.Client.SceneItems.SetSceneItemTransformAsync(
                new(
                    sceneItemId: obs.ColorItem,
                    sceneItemTransform: new ObsSceneItemTransformPatch
                    {
                        PositionX = 10,
                        Rotation = 45,
                    },
                    sceneName: obs.Name
                ),
                token
            )
        ),
        new("GetSceneItemEnabled", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemEnabledAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        ),
        new("SetSceneItemEnabled", (obs, token) =>
            obs.Client.SceneItems.SetSceneItemEnabledAsync(
                new(obs.ColorItem, sceneItemEnabled: true, sceneName: obs.Name),
                token
            )
        ),
        new("GetSceneItemLocked", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemLockedAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        ),
        new("SetSceneItemLocked", (obs, token) =>
            obs.Client.SceneItems.SetSceneItemLockedAsync(
                new(obs.ColorItem, sceneItemLocked: false, sceneName: obs.Name),
                token
            )
        ),
        new("GetSceneItemIndex", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemIndexAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        ),
        new("SetSceneItemIndex", (obs, token) =>
            obs.Client.SceneItems.SetSceneItemIndexAsync(
                new(obs.ColorItem, sceneItemIndex: 0, sceneName: obs.Name),
                token
            )
        ),
        new("GetSceneItemBlendMode", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemBlendModeAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        ),
        new("SetSceneItemBlendMode", (obs, token) =>
            obs.Client.SceneItems.SetSceneItemBlendModeAsync(
                new(
                    sceneItemId: obs.ColorItem,
                    sceneItemBlendMode: BlendMode.Normal,
                    sceneName: obs.Name
                ),
                token
            )
        ),
        // Requests of obs-websocket 5.8.
        new("GetSceneItemBlendMethod", (obs, token) =>
            obs.Client.SceneItems.GetSceneItemBlendMethodAsync(
                new(obs.ColorItem, sceneName: obs.Name),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.UnknownRequestType],
        },
        new("SetSceneItemBlendMethod", (obs, token) =>
            obs.Client.SceneItems.SetSceneItemBlendMethodAsync(
                new(
                    sceneItemId: obs.ColorItem,
                    sceneItemBlendMethod: BlendMethod.Default,
                    sceneName: obs.Name
                ),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.UnknownRequestType],
        },
    ];

    private static async Task CreateAndRemoveAsync(LiveScene obs, CancellationToken token)
    {
        CreateSceneItemResponseData item = await obs.Client.SceneItems.CreateSceneItemAsync(
            new(sceneName: obs.Name, sourceName: obs.Color),
            token
        );
        await obs.Client.SceneItems.RemoveSceneItemAsync(
            new(item.SceneItemId, sceneName: obs.Name),
            token
        );
    }
}
