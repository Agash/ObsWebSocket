using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Scenes</c> category, alongside its generated requests.</summary>
public readonly partial struct ScenesGroup
{
    private static readonly TimeSpan s_confirmationMargin = TimeSpan.FromSeconds(2);

    /// <summary>Tells whether there is a scene of that name.</summary>
    /// <param name="sceneName">The name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether there is one on the main canvas.</returns>
    public async Task<bool> SceneExistsAsync(
        string sceneName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(sceneName);
        GetSceneListResponseData scenes = await client
            .Scenes.GetSceneListAsync(new GetSceneListRequestData(), cancellationToken)
            .ConfigureAwait(false);
        return scenes.Scenes.Exists(scene => scene.SceneName == sceneName);
    }

    /// <summary>Switches the program scene.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="transitionName">The transition to use from now on, or <see langword="null"/> for the current one.</param>
    /// <param name="transitionDuration">
    /// How long the transition takes from now on, or <see langword="null"/> to leave that as it is.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has begun to switch.</returns>
    /// <remarks>
    /// While another transition runs, OBS ignores a change of the transition and reports no error. The scene then
    /// changes with the transition that was set before.
    /// </remarks>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such scene.</exception>
    public async Task SwitchProgramSceneAsync(
        SceneHandle scene,
        string? transitionName = null,
        TimeSpan? transitionDuration = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!string.IsNullOrEmpty(transitionName))
        {
            await client
                .Transitions.SetCurrentSceneTransitionAsync(
                    new SetCurrentSceneTransitionRequestData(transitionName: transitionName),
                    cancellationToken
                )
                .ConfigureAwait(false);
        }

        if (transitionDuration is { } duration)
        {
            await client
                .Transitions.SetCurrentSceneTransitionDurationAsync(
                    new SetCurrentSceneTransitionDurationRequestData(
                        transitionDuration: (int)duration.TotalMilliseconds
                    ),
                    cancellationToken
                )
                .ConfigureAwait(false);
        }

        await client.Scene(scene).SetCurrentProgramAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Switches the program scene and waits until the transition is over.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="transitionName">The transition to use from now on, or <see langword="null"/> for the current one.</param>
    /// <param name="transitionDuration">
    /// How long the transition takes from now on, or <see langword="null"/> to leave that as it is.
    /// </param>
    /// <param name="timeout">
    /// How long to wait: by default two seconds longer than the transition takes, or than a request may take when no
    /// duration is given.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS shows the scene.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such scene.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not confirm the switch in time.</exception>
    public async Task SwitchProgramSceneAndWaitAsync(
        SceneHandle scene,
        string? transitionName = null,
        TimeSpan? transitionDuration = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        GetSceneListResponseData scenes = await client
            .Scenes.GetSceneListAsync(new GetSceneListRequestData(), cancellationToken)
            .ConfigureAwait(false);
        if (IsScene(scene, scenes.CurrentProgramSceneName, scenes.CurrentProgramSceneUuid))
        {
            // OBS reports no change when there is none.
            return;
        }

        ScenesGroup group = this;
        _ = await client
            .SendAndWaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
                token =>
                    group.SwitchProgramSceneAsync(scene, transitionName, transitionDuration, token),
                changed => IsScene(scene, changed.EventData.SceneName, changed.EventData.SceneUuid),
                timeout
                    ?? (transitionDuration ?? client._options.Value.RequestTimeout)
                        + s_confirmationMargin,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <summary>Switches the preview scene, which needs studio mode.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has switched.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because studio mode is off.</exception>
    public Task SwitchPreviewSceneAsync(
        SceneHandle scene,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        return client.Scene(scene).SetCurrentPreviewAsync(cancellationToken);
    }

    /// <summary>Switches the preview scene and waits until OBS reports it.</summary>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="timeout">How long to wait: by default two seconds longer than a request may take.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS shows the scene in the preview.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because studio mode is off.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not confirm the switch in time.</exception>
    public async Task SwitchPreviewSceneAndWaitAsync(
        SceneHandle scene,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        GetSceneListResponseData scenes = await client
            .Scenes.GetSceneListAsync(new GetSceneListRequestData(), cancellationToken)
            .ConfigureAwait(false);
        if (IsScene(scene, scenes.CurrentPreviewSceneName, scenes.CurrentPreviewSceneUuid))
        {
            return;
        }

        ScenesGroup group = this;
        _ = await client
            .SendAndWaitForEventAsync<CurrentPreviewSceneChangedEventArgs>(
                token => group.SwitchPreviewSceneAsync(scene, token),
                changed => IsScene(scene, changed.EventData.SceneName, changed.EventData.SceneUuid),
                timeout ?? (client._options.Value.RequestTimeout + s_confirmationMargin),
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    private static bool IsScene(SceneHandle scene, string? name, string? uuid) =>
        scene.IsResolved ? scene.Uuid == uuid : scene.Name == name;

    /// <summary>
    /// Looks up a scene's uuid, so the handle survives a rename and needs no canvas.
    /// </summary>
    /// <param name="scene">The scene to resolve. Already-resolved handles are returned unchanged.</param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when no scene has that name, listing the scenes that do exist.
    /// </exception>
    public async ValueTask<SceneHandle> ResolveAsync(
        SceneHandle scene,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.IsResolved)
        {
            return scene;
        }

        GetSceneListResponseData scenes = await this.GetSceneListAsync(
                new GetSceneListRequestData(canvasUuid: scene.Canvas.Uuid),
                cancellationToken
            )
            .ConfigureAwait(false);

        ObsScene? match = scenes.Scenes.Find(s =>
            string.Equals(s.SceneName, scene.Name, StringComparison.Ordinal)
        );

        return match is not null
            ? SceneHandle.FromUuid(match.SceneUuid)
            : throw ObsWebSocketResourceNotFoundException.For(
                "scene",
                scene.Name!,
                scenes.Scenes.ConvertAll(s => s.SceneName),
                scene.Canvas
            );
    }
}
