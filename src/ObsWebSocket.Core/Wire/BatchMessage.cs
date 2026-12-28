using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>Several requests OBS carries out together.</summary>
internal sealed record BatchMessage(
    string BatchId,
    bool? HaltOnFailure,
    RequestBatchExecutionType? ExecutionType,
    IReadOnlyList<RequestMessage> Requests
) : ClientMessage(WebSocketOpCode.RequestBatch);
