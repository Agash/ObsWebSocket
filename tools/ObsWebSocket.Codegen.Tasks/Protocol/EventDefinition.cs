namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>An event of the protocol.</summary>
/// <param name="EventType">Its name.</param>
/// <param name="EventSubscription">The subscription OBS sends it for.</param>
/// <param name="Category">Its category, such as <c>scene items</c>.</param>
/// <param name="Description">What it tells.</param>
/// <param name="Complexity">How hard it is to use, from 1 to 5.</param>
/// <param name="RpcVersion">The RPC version it belongs to.</param>
/// <param name="InitialVersion">The first version of obs-websocket with it.</param>
/// <param name="Deprecated">Whether it is deprecated.</param>
/// <param name="DataFields">What it carries.</param>
internal sealed record EventDefinition(
    string EventType,
    string EventSubscription,
    string Category,
    string Description,
    int Complexity,
    int RpcVersion,
    string InitialVersion,
    bool Deprecated,
    IReadOnlyList<FieldDefinition> DataFields
);
