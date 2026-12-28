using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>A request.</summary>
internal sealed record RequestMessage(string RequestId, ObsRequest Request)
    : ClientMessage(WebSocketOpCode.Request);
