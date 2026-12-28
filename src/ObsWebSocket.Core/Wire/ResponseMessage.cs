namespace ObsWebSocket.Core.Wire;

/// <summary>The answer to a request.</summary>
internal sealed record ResponseMessage(ObsRequestResult Result) : ServerMessage;
