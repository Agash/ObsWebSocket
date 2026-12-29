using System.Text.Json;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about inputs and what they play.</summary>
internal static class InputSamples
{
    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetInputList", (obs, token) => obs.Client.Inputs.GetInputListAsync(new(), token)),
        new("GetInputKindList", (obs, token) =>
            obs.Client.Inputs.GetInputKindListAsync(new(unversioned: true), token)
        ),
        new("GetSpecialInputs", (obs, token) => obs.Client.Inputs.GetSpecialInputsAsync(token)),
        new("CreateInput", CreateAndRemoveAsync),
        new("RemoveInput", CreateAndRemoveAsync),
        new("SetInputName", async (obs, token) =>
        {
            string renamed = LiveScene.NewName("renamed");
            await obs.Client.Inputs.SetInputNameAsync(new(renamed, inputName: obs.Color), token);
            await obs.Client.Inputs.SetInputNameAsync(new(obs.Color, inputName: renamed), token);
        }),
        new("GetInputDefaultSettings", (obs, token) =>
            obs.Client.Inputs.GetInputDefaultSettingsAsync(new(obs.Kinds.Color), token)
        ),
        new("GetInputSettings", (obs, token) =>
            obs.Client.Inputs.GetInputSettingsAsync(new(inputName: obs.Color), token)
        ),
        new("SetInputSettings", (obs, token) =>
            obs.Client.Inputs.SetInputSettingsAsync(
                new(JsonElement.Parse("""{"width":320}"""), inputName: obs.Color),
                token
            )
        ),
        new("GetInputMute", (obs, token) =>
            obs.Client.Inputs.GetInputMuteAsync(new(inputName: obs.Audio), token)
        ),
        new("SetInputMute", (obs, token) =>
            obs.Client.Inputs.SetInputMuteAsync(new(inputMuted: true, inputName: obs.Audio), token)
        ),
        new("ToggleInputMute", (obs, token) =>
            obs.Client.Inputs.ToggleInputMuteAsync(new(inputName: obs.Audio), token)
        ),
        new("GetInputVolume", (obs, token) =>
            obs.Client.Inputs.GetInputVolumeAsync(new(inputName: obs.Audio), token)
        ),
        new("SetInputVolume", (obs, token) =>
            obs.Client.Inputs.SetInputVolumeAsync(
                new(inputName: obs.Audio, inputVolumeMul: 1),
                token
            )
        ),
        new("GetInputAudioBalance", (obs, token) =>
            obs.Client.Inputs.GetInputAudioBalanceAsync(new(inputName: obs.Audio), token)
        ),
        new("SetInputAudioBalance", (obs, token) =>
            obs.Client.Inputs.SetInputAudioBalanceAsync(new(0.5, inputName: obs.Audio), token)
        ),
        new("GetInputAudioSyncOffset", (obs, token) =>
            obs.Client.Inputs.GetInputAudioSyncOffsetAsync(new(inputName: obs.Audio), token)
        ),
        new("SetInputAudioSyncOffset", (obs, token) =>
            obs.Client.Inputs.SetInputAudioSyncOffsetAsync(new(0, inputName: obs.Audio), token)
        ),
#pragma warning disable CS0618 // OBS still answers the deprecated requests.
        new("GetInputAudioMonitorType", (obs, token) =>
            obs.Client.Inputs.GetInputAudioMonitorTypeAsync(new(inputName: obs.Audio), token)
        ),
        new("SetInputAudioMonitorType", (obs, token) =>
            obs.Client.Inputs.SetInputAudioMonitorTypeAsync(
                new(MonitorType.None, inputName: obs.Audio),
                token
            )
        ),
#pragma warning restore CS0618
        // Requests of obs-websocket 5.8.
        new("GetInputAudioMonitorEnabled", (obs, token) =>
            obs.Client.Inputs.GetInputAudioMonitorEnabledAsync(new(inputName: obs.Audio), token)
        )
        {
            Refusals = [RequestStatusCode.UnknownRequestType],
        },
        new("SetInputAudioMonitorEnabled", (obs, token) =>
            obs.Client.Inputs.SetInputAudioMonitorEnabledAsync(
                new(monitorEnabled: false, inputName: obs.Audio),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.UnknownRequestType],
        },
        new("GetInputAudioTracks", (obs, token) =>
            obs.Client.Inputs.GetInputAudioTracksAsync(new(inputName: obs.Audio), token)
        ),
        new("SetInputAudioTracks", async (obs, token) =>
        {
            GetInputAudioTracksResponseData tracks =
                await obs.Client.Inputs.GetInputAudioTracksAsync(new(inputName: obs.Audio), token);
            await obs.Client.Inputs.SetInputAudioTracksAsync(
                new(tracks.InputAudioTracks, inputName: obs.Audio),
                token
            );
        }),
        new("GetInputDeinterlaceMode", (obs, token) =>
            obs.Client.Inputs.GetInputDeinterlaceModeAsync(new(inputName: obs.Media), token)
        ),
        new("SetInputDeinterlaceMode", (obs, token) =>
            obs.Client.Inputs.SetInputDeinterlaceModeAsync(
                new(DeinterlaceMode.Disable, inputName: obs.Media),
                token
            )
        ),
        new("GetInputDeinterlaceFieldOrder", (obs, token) =>
            obs.Client.Inputs.GetInputDeinterlaceFieldOrderAsync(new(inputName: obs.Media), token)
        ),
        new("SetInputDeinterlaceFieldOrder", (obs, token) =>
            obs.Client.Inputs.SetInputDeinterlaceFieldOrderAsync(
                new(DeinterlaceFieldOrder.Top, inputName: obs.Media),
                token
            )
        ),
        new("GetInputPropertiesListPropertyItems", (obs, token) =>
            obs.Client.Inputs.GetInputPropertiesListPropertyItemsAsync(
                new("device_id", inputName: obs.Audio),
                token
            )
        ),
        new("PressInputPropertiesButton", (obs, token) =>
            obs.Client.Inputs.PressInputPropertiesButtonAsync(
                new("obsws-test-absent", inputName: obs.Color),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("GetMediaInputStatus", (obs, token) =>
            obs.Client.MediaInputs.GetMediaInputStatusAsync(new(inputName: obs.Media), token)
        ),
        new("TriggerMediaInputAction", (obs, token) => obs.PlayMediaAsync(token)),
        new("SetMediaInputCursor", async (obs, token) =>
        {
            await obs.PlayMediaAsync(token);
            await obs.Client.MediaInputs.SetMediaInputCursorAsync(
                new(1000, inputName: obs.Media),
                token
            );
        }),
        new("OffsetMediaInputCursor", async (obs, token) =>
        {
            await obs.PlayMediaAsync(token);
            await obs.Client.MediaInputs.OffsetMediaInputCursorAsync(
                new(100, inputName: obs.Media),
                token
            );
        }),
    ];

    private static async Task CreateAndRemoveAsync(LiveScene obs, CancellationToken token)
    {
        InputHandle input = await obs.AddColorAsync(token);
        await obs.Client.Inputs.RemoveInputAsync(new(inputUuid: input.Uuid), token);
    }
}
