using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>SceneItems</c> category, alongside its generated requests.</summary>
public readonly partial struct SceneItemsGroup
{
    /// <summary>Shows or hides a source in a scene.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="sourceName">The name of the source.</param>
    /// <param name="isEnabled">Whether the scene shows it.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has shown or hidden it.</returns>
    /// <exception cref="ObsWebSocketResourceNotFoundException">The scene does not have the source.</exception>
    public async Task SetSceneItemEnabledAsync(
        SceneHandle scene,
        string sourceName,
        bool isEnabled,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrEmpty(sourceName);
        SceneItemHandle item = await ResolveAsync(
                scene.Item(sourceName),
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        await client
            .SceneItem(item)
            .SetEnabledAsync(isEnabled, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Shows a source in a scene when it is hidden, and hides it when it is shown.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="sourceName">The name of the source.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether the scene shows it now.</returns>
    /// <exception cref="ObsWebSocketResourceNotFoundException">The scene does not have the source.</exception>
    public async Task<bool> ToggleSceneItemEnabledAsync(
        SceneHandle scene,
        string sourceName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrEmpty(sourceName);
        SceneItemHandle item = await ResolveAsync(
                scene.Item(sourceName),
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        return await client
            .SceneItem(item)
            .ToggleEnabledAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Looks for a source in a scene.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="sourceName">The name of the source.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The id of its item, or <see langword="null"/> when there is no such scene or source.</returns>
    public async Task<long?> FindSceneItemIdAsync(
        SceneHandle scene,
        string sourceName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrEmpty(sourceName);
        try
        {
            GetSceneItemIdResponseData found = await client
                .SceneItems.GetSceneItemIdAsync(
                    new GetSceneItemIdRequestData(
                        sourceName: sourceName,
                        canvasUuid: scene.Canvas.Uuid,
                        sceneName: scene.Name,
                        sceneUuid: scene.Uuid
                    ),
                    cancellationToken
                )
                .ConfigureAwait(false);
            return found.SceneItemId;
        }
        catch (ObsWebSocketRequestException exception)
            when (exception.StatusCode is RequestStatusCode.ResourceNotFound)
        {
            // Deliberately not logged: not there is an answer to this question.
            return null;
        }
    }

    /// <summary>
    /// Looks up the numeric id OBS gave a source inside a scene.
    /// </summary>
    /// <remarks>
    /// The one resolution that is not a convenience. OBS addresses scene items by a number nothing
    /// else tells you, so <c>GetSceneItemId</c> is the only way in.
    /// </remarks>
    /// <param name="item">The scene and source name to look up.</param>
    /// <param name="searchOffset">
    /// Which match to take when a source appears more than once in the scene. 0 is the first from
    /// the bottom; -1 is the topmost.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when the scene holds no such source, listing the sources it does hold.
    /// </exception>
    public async ValueTask<SceneItemHandle> ResolveAsync(
        UnresolvedSceneItem item,
        int searchOffset = 0,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(item);

        try
        {
            GetSceneItemIdResponseData found = await this.GetSceneItemIdAsync(
                    new GetSceneItemIdRequestData(
                        sourceName: item.SourceName,
                        canvasUuid: item.Scene.Canvas.Uuid,
                        sceneName: item.Scene.Name,
                        sceneUuid: item.Scene.Uuid,
                        searchOffset: searchOffset
                    ),
                    cancellationToken
                )
                .ConfigureAwait(false);

            return SceneItemHandle.For(item.Scene, found.SceneItemId);
        }
        catch (ObsWebSocketRequestException ex)
            when (ex.StatusCode == Protocol.Generated.RequestStatusCode.ResourceNotFound)
        {
            // OBS says only that it did not find it. The scene's contents are one more request and
            // turn that into something the caller can act on.
            List<string> present = [];
            try
            {
                GetSceneItemListResponseData items = await this.GetSceneItemListAsync(
                        new GetSceneItemListRequestData(
                            canvasUuid: item.Scene.Canvas.Uuid,
                            sceneName: item.Scene.Name,
                            sceneUuid: item.Scene.Uuid
                        ),
                        cancellationToken
                    )
                    .ConfigureAwait(false);
                present = items.SceneItems.ConvertAll(i => i.SourceName);
            }
            catch (ObsWebSocketRequestException)
            {
                // Deliberately not logged: the scene may be gone too, and the original failure is
                // the one worth reporting.
            }

            throw ObsWebSocketResourceNotFoundException.For(
                $"source in {item.Scene}",
                item.SourceName,
                present,
                item.Scene.Canvas,
                ex
            );
        }
    }
}
