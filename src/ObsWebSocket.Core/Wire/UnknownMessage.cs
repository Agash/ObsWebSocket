using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>A kind of message this version does not know.</summary>
internal sealed record UnknownMessage(WebSocketOpCode OpCode) : ServerMessage;
