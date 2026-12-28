using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>A change of the subscriptions; without a value they stay as they are.</summary>
internal sealed record ReidentifyMessage(EventSubscription? EventSubscriptions)
    : ClientMessage(WebSocketOpCode.Reidentify);
