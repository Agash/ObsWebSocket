namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>A request of the protocol.</summary>
/// <param name="RequestType">Its name.</param>
/// <param name="Category">Its category, such as <c>scene items</c>.</param>
/// <param name="Description">What it does.</param>
/// <param name="Complexity">How hard it is to use, from 1 to 5.</param>
/// <param name="RpcVersion">The RPC version it belongs to.</param>
/// <param name="InitialVersion">The first version of obs-websocket with it.</param>
/// <param name="Deprecated">Whether it is deprecated.</param>
/// <param name="RequestFields">What it takes.</param>
/// <param name="ResponseFields">What OBS answers.</param>
internal sealed record RequestDefinition(
    string RequestType,
    string Category,
    string Description,
    int Complexity,
    int RpcVersion,
    string InitialVersion,
    bool Deprecated,
    IReadOnlyList<FieldDefinition> RequestFields,
    IReadOnlyList<FieldDefinition> ResponseFields
);
