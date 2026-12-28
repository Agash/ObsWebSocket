using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>A message to OBS.</summary>
internal closed record ClientMessage(WebSocketOpCode OpCode);

/// <summary>The answer to the greeting.</summary>
internal sealed record IdentifyMessage(
    int RpcVersion,
    string? Authentication,
    EventSubscription EventSubscriptions
) : ClientMessage(WebSocketOpCode.Identify);

/// <summary>A change of the subscriptions; without a value they stay as they are.</summary>
internal sealed record ReidentifyMessage(EventSubscription? EventSubscriptions)
    : ClientMessage(WebSocketOpCode.Reidentify);

/// <summary>A request.</summary>
internal sealed record RequestMessage(string RequestId, ObsRequest Request)
    : ClientMessage(WebSocketOpCode.Request);

/// <summary>Several requests OBS carries out together.</summary>
internal sealed record BatchMessage(
    string BatchId,
    bool? HaltOnFailure,
    RequestBatchExecutionType? ExecutionType,
    IReadOnlyList<RequestMessage> Requests
) : ClientMessage(WebSocketOpCode.RequestBatch);
