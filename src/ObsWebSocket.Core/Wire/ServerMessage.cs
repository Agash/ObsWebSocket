using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>A message from OBS.</summary>
internal closed record ServerMessage;

/// <summary>The greeting, with the challenge when a password is set.</summary>
internal sealed record HelloMessage(HelloPayload Payload) : ServerMessage;

/// <summary>OBS accepted the client, or a change of its subscriptions.</summary>
internal sealed record IdentifiedMessage(int NegotiatedRpcVersion) : ServerMessage;

/// <summary>Something happened in OBS.</summary>
internal sealed record EventMessage(string EventType, ObsPayload Data) : ServerMessage;

/// <summary>The answer to a request.</summary>
internal sealed record ResponseMessage(ObsRequestResult Result) : ServerMessage;

/// <summary>The answers to a batch, in the order OBS finished them.</summary>
internal sealed record BatchResponseMessage(string BatchId, IReadOnlyList<ObsRequestResult> Results)
    : ServerMessage;

/// <summary>A kind of message this version does not know.</summary>
internal sealed record UnknownMessage(WebSocketOpCode OpCode) : ServerMessage;
