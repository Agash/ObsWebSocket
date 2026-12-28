using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>The answer to the greeting.</summary>
internal sealed record IdentifyMessage(
    int RpcVersion,
    string? Authentication,
    EventSubscription EventSubscriptions
) : ClientMessage(WebSocketOpCode.Identify);
