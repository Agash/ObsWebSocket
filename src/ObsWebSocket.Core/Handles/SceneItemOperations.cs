using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

public readonly partial struct SceneItemOperations
{
    /// <summary>Gets the scene this item lives in.</summary>
    public SceneOperations Scene => new(client, handle.Scene);

    /// <summary>Shows the source when the scene hides it, and hides it when the scene shows it.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether the scene shows it now.</returns>
    public async Task<bool> ToggleEnabledAsync(CancellationToken cancellationToken = default)
    {
        SceneItemOperations item = new(client, handle);
        GetSceneItemEnabledResponseData current = await item.GetEnabledAsync(cancellationToken)
            .ConfigureAwait(false);
        await item.SetEnabledAsync(!current.SceneItemEnabled, cancellationToken)
            .ConfigureAwait(false);
        return !current.SceneItemEnabled;
    }
}
