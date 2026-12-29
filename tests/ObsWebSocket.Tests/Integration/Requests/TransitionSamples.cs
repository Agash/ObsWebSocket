using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about transitions.</summary>
internal static class TransitionSamples
{
    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetTransitionKindList", (obs, token) =>
            obs.Client.Transitions.GetTransitionKindListAsync(token)
        ),
        new("GetSceneTransitionList", (obs, token) =>
            obs.Client.Transitions.GetSceneTransitionListAsync(token)
        ),
        new("GetCurrentSceneTransition", (obs, token) =>
            obs.Client.Transitions.GetCurrentSceneTransitionAsync(token)
        ),
        new("GetCurrentSceneTransitionCursor", (obs, token) =>
            obs.Client.Transitions.GetCurrentSceneTransitionCursorAsync(token)
        ),
        new("SetCurrentSceneTransition", async (obs, token) =>
        {
            GetCurrentSceneTransitionResponseData current =
                await obs.Client.Transitions.GetCurrentSceneTransitionAsync(token);
            await obs.Client.Transitions.SetCurrentSceneTransitionAsync(
                new(current.TransitionName),
                token
            );
        }),
        new("SetCurrentSceneTransitionDuration", async (obs, token) =>
        {
            GetCurrentSceneTransitionResponseData current =
                await obs.Client.Transitions.GetCurrentSceneTransitionAsync(token);
            await obs.Client.Transitions.SetCurrentSceneTransitionDurationAsync(
                new(current.TransitionDuration ?? 300),
                token
            );
        }),
        new("SetTBarPosition", (obs, token) =>
            obs.InStudioModeAsync(
                () => obs.Client.Transitions.SetTBarPositionAsync(new(0, release: true), token),
                token
            )
        ),
        new("TriggerStudioModeTransition", (obs, token) =>
            obs.InStudioModeAsync(
                () => obs.Client.Transitions.TriggerStudioModeTransitionAsync(token),
                token
            )
        ),
    ];
}
