using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

public readonly partial struct SceneOperations
{
    /// <summary>
    /// Looks up this scene's uuid, so later requests survive a rename.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when no scene has that name, listing the scenes that do.
    /// </exception>
    public async ValueTask<SceneOperations> ResolveAsync(
        CancellationToken cancellationToken = default
    ) =>
        new(
            client,
            await client.Scenes.ResolveAsync(handle, cancellationToken).ConfigureAwait(false)
        );

    /// <summary>A scene item in this scene, by the numeric id OBS assigned it.</summary>
    /// <param name="sceneItemId">The id, which <c>GetSceneItemList</c> or an event reports.</param>
    public SceneItemOperations Item(long sceneItemId) => new(client, handle.Item(sceneItemId));

    /// <summary>
    /// A scene item in this scene, by the name of the source it shows.
    /// </summary>
    /// <remarks>
    /// Unlike the other lookups this one is not a convenience: OBS addresses scene items by a
    /// number that only <c>GetSceneItemId</c> reports.
    /// </remarks>
    /// <param name="sourceName">The name of the source the item shows.</param>
    /// <param name="searchOffset">
    /// Which match to take when the source appears more than once. 0 is the first from the bottom;
    /// -1 is the topmost.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when the scene holds no such source, listing the sources it does hold.
    /// </exception>
    public async ValueTask<SceneItemOperations> ItemAsync(
        string sourceName,
        int searchOffset = 0,
        CancellationToken cancellationToken = default
    ) =>
        new(
            client,
            await client
                .SceneItems.ResolveAsync(handle.Item(sourceName), searchOffset, cancellationToken)
                .ConfigureAwait(false)
        );

    /// <summary>This scene addressed as a source, for the requests that take any source.</summary>
    public SourceOperations AsSource() => new(client, handle.AsSource());

    /// <inheritdoc cref="InputsGroup.CreateInputAsync{T}(SceneHandle, string, T, bool, CancellationToken)"/>
    public Task<CreateInputResponseData> CreateInputAsync<T>(
        string inputName,
        T settings,
        bool sceneItemEnabled = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsInputSettings<T> =>
        client.Inputs.CreateInputAsync(
            handle,
            inputName,
            settings,
            sceneItemEnabled,
            cancellationToken
        );
}
