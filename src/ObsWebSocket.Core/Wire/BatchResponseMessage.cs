namespace ObsWebSocket.Core.Wire;

/// <summary>The answers to a batch, in the order OBS finished them.</summary>
internal sealed record BatchResponseMessage(string BatchId, IReadOnlyList<ObsRequestResult> Results)
    : ServerMessage;
