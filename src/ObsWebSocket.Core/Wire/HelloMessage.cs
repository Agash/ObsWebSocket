using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Core.Wire;

/// <summary>The greeting, with the challenge when a password is set.</summary>
internal sealed record HelloMessage(HelloPayload Payload) : ServerMessage;
