namespace ObsWebSocket.Core.Handles;

/// <summary>
/// A scene item: a scene, and the numeric id OBS gave one source inside it.
/// </summary>
/// <remarks>
/// The id is only meaningful within its scene, and only while the item exists. Removing the item
/// and adding it back gives a new one.
/// </remarks>
public sealed record SceneItemHandle
{
    private SceneItemHandle(SceneHandle scene, long sceneItemId)
    {
        Scene = scene;
        SceneItemId = sceneItemId;
    }

    /// <summary>Gets the scene the item lives in.</summary>
    public SceneHandle Scene { get; }

    /// <summary>Gets the numeric id OBS assigned the item.</summary>
    public long SceneItemId { get; }

    /// <summary>Builds a handle for an id already known.</summary>
    public static SceneItemHandle For(SceneHandle scene, long sceneItemId)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegative(sceneItemId);
        return new SceneItemHandle(scene, sceneItemId);
    }

    /// <inheritdoc cref="ToString()"/>
    public override string ToString() => $"item {SceneItemId} in {Scene}";
}
