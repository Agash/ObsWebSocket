using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Core.Wire;

/// <summary>A message to OBS.</summary>
internal closed record ClientMessage(WebSocketOpCode OpCode);
