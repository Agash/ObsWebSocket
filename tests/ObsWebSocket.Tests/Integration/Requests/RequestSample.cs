using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>Sends one request of the protocol to OBS, in a way that leaves OBS as it was.</summary>
/// <param name="RequestType">The request.</param>
/// <param name="Send">Sends it, with what it needs before and after.</param>
internal sealed record RequestSample(
    string RequestType,
    Func<LiveScene, CancellationToken, Task> Send
)
{
    /// <summary>Gets the refusals that are right for what is sent, or for how OBS is set up.</summary>
    public IReadOnlyList<RequestStatusCode> Refusals { get; init; } = [];
}
