namespace ObsWebSocket.Core.Handles;

/// <summary>
/// A scene item named by its source rather than its id, which OBS cannot act on until the id is
/// looked up.
/// </summary>
/// <remarks>
/// A separate type rather than a nullable id, so a scene item that has not been resolved cannot be
/// passed to a request that needs one.
/// </remarks>
public sealed record UnresolvedSceneItem(SceneHandle Scene, string SourceName);
