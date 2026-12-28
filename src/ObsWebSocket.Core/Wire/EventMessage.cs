namespace ObsWebSocket.Core.Wire;

/// <summary>Something happened in OBS.</summary>
internal sealed record EventMessage(string EventType, ObsPayload Data) : ServerMessage;
