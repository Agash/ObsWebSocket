using System.Text.Json;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Requests;

namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about OBS as a whole, its canvases and its windows.</summary>
internal static class GeneralSamples
{
    /// <summary>A name nothing has. What would open a window is sent for it, since no request closes one.</summary>
    private const string Absent = "obsws-test-absent";

    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetVersion", (obs, token) => obs.Client.General.GetVersionAsync(token)),
        new("GetStats", (obs, token) => obs.Client.General.GetStatsAsync(token)),
        new("BroadcastCustomEvent", (obs, token) =>
            obs.Client.General.BroadcastCustomEventAsync(
                new(JsonElement.Parse("""{"test":true}""")),
                token
            )
        ),
        new("CallVendorRequest", (obs, token) =>
            obs.Client.General.CallVendorRequestAsync(
                new(
                    vendorName: Absent,
                    requestType: "Request",
                    requestData: JsonElement.Parse("""{"test":true}""")
                ),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("GetHotkeyList", (obs, token) => obs.Client.General.GetHotkeyListAsync(token)),
        new("TriggerHotkeyByName", (obs, token) =>
            obs.Client.General.TriggerHotkeyByNameAsync(
                new("libobs.mute", contextName: obs.Audio),
                token
            )
        ),
        new("TriggerHotkeyByKeySequence", (obs, token) =>
            obs.Client.General.TriggerHotkeyByKeySequenceAsync(
                new(keyId: "OBS_KEY_F13", keyModifiers: new KeyModifiers(control: true)),
                token
            )
        ),
        new("GetCanvasList", (obs, token) => obs.Client.Canvases.GetCanvasListAsync(token)),
        new("GetStudioModeEnabled", (obs, token) => obs.Client.Ui.GetStudioModeEnabledAsync(token)),
        new("SetStudioModeEnabled", (obs, token) =>
            obs.InStudioModeAsync(() => Task.CompletedTask, token)
        ),
        new("GetMonitorList", (obs, token) => obs.Client.Ui.GetMonitorListAsync(token)),
        new("OpenInputPropertiesDialog", (obs, token) =>
            obs.Client.Ui.OpenInputPropertiesDialogAsync(new(inputName: Absent), token)
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("OpenInputFiltersDialog", (obs, token) =>
            obs.Client.Ui.OpenInputFiltersDialogAsync(new(inputName: Absent), token)
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("OpenInputInteractDialog", (obs, token) =>
            obs.Client.Ui.OpenInputInteractDialogAsync(new(inputName: Absent), token)
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("OpenSourceProjector", (obs, token) =>
            obs.Client.Ui.OpenSourceProjectorAsync(new(sourceName: Absent), token)
        )
        {
            Refusals = [RequestStatusCode.ResourceNotFound],
        },
        new("OpenVideoMixProjector", (obs, token) =>
            obs.Client.Ui.OpenVideoMixProjectorAsync(
                new(VideoMixType.Program, monitorIndex: 99),
                token
            )
        )
        {
            Refusals = [RequestStatusCode.RequestFieldOutOfRange],
        },
    ];
}
