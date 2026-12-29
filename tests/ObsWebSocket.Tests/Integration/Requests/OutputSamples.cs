using System.Text.Json;
using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about outputs that start none.</summary>
internal static class OutputSamples
{
    /// <summary>A name no output has, for what would start one or break it.</summary>
    private const string Absent = "obsws-test-absent";

    public static IReadOnlyList<RequestSample> All { get; } =
    [
        // Reading it once more would crash OBS (#25).
        new("GetOutputList", (obs, _) =>
        {
            Assert.IsNotEmpty(obs.Outputs.Outputs);
            return Task.CompletedTask;
        }),
        new("GetOutputStatus", (obs, token) =>
            obs.Client.Outputs.GetOutputStatusAsync(new(obs.Outputs.Outputs[0].OutputName), token)
        ),
        new("GetOutputSettings", (obs, token) =>
            obs.Client.Outputs.GetOutputSettingsAsync(new(obs.Outputs.Outputs[0].OutputName), token)
        ),
        new("SetOutputSettings", (obs, token) =>
            obs.Client.Outputs.SetOutputSettingsAsync(
                new(outputName: Absent, outputSettings: JsonElement.Parse("""{"path":"test"}""")),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("StartOutput", (obs, token) => obs.Client.Outputs.StartOutputAsync(new(Absent), token))
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("ToggleOutput", (obs, token) =>
            obs.Client.Outputs.ToggleOutputAsync(new(Absent), token)
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("StopOutput", (obs, token) => obs.Client.Outputs.StopOutputAsync(new(Absent), token))
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("GetVirtualCamStatus", (obs, token) =>
            obs.Client.Outputs.GetVirtualCamStatusAsync(token)
        )
        {
            Refusals = [RequestStatusCode.InvalidResourceState],
        },
        new("StopVirtualCam", (obs, token) => obs.Client.Outputs.StopVirtualCamAsync(token))
        {
            Refusals = [RequestStatusCode.OutputNotRunning, RequestStatusCode.InvalidResourceState],
        },
        new("GetReplayBufferStatus", (obs, token) =>
            obs.Client.Outputs.GetReplayBufferStatusAsync(token)
        )
        {
            Refusals = [RequestStatusCode.InvalidResourceState],
        },
        new("StopReplayBuffer", (obs, token) => obs.Client.Outputs.StopReplayBufferAsync(token))
        {
            Refusals = [RequestStatusCode.OutputNotRunning, RequestStatusCode.InvalidResourceState],
        },
        new("SaveReplayBuffer", (obs, token) => obs.Client.Outputs.SaveReplayBufferAsync(token))
        {
            Refusals = [RequestStatusCode.OutputNotRunning, RequestStatusCode.InvalidResourceState],
        },
        new("GetLastReplayBufferReplay", (obs, token) =>
            obs.Client.Outputs.GetLastReplayBufferReplayAsync(token)
        )
        {
            Refusals = [RequestStatusCode.OutputNotRunning, RequestStatusCode.InvalidResourceState],
        },
        new("GetRecordStatus", (obs, token) => obs.Client.Record.GetRecordStatusAsync(token)),
        new("GetStreamStatus", (obs, token) => obs.Client.Stream.GetStreamStatusAsync(token)),
        new("StopStream", (obs, token) => obs.Client.Stream.StopStreamAsync(token))
        {
            Refusals = [RequestStatusCode.OutputNotRunning],
        },
        new("SendStreamCaption", (obs, token) =>
            obs.Client.Stream.SendStreamCaptionAsync(new("test"), token)
        )
        {
            Refusals = [RequestStatusCode.OutputNotRunning],
        },
    ];
}
