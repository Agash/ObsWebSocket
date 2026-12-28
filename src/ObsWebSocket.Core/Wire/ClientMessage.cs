using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Wire;

/// <summary>A message to OBS.</summary>
internal closed record ClientMessage(WebSocketOpCode OpCode);
