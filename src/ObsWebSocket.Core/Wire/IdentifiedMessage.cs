namespace ObsWebSocket.Core.Wire;

/// <summary>OBS accepted the client, or a change of its subscriptions.</summary>
internal sealed record IdentifiedMessage(int NegotiatedRpcVersion) : ServerMessage;
