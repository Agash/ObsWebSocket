using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>Finds the fields of answers and events that OBS can send as <see langword="null"/>.</summary>
/// <remarks>
/// The protocol says so only in some descriptions. The fields listed here were read from the handlers of obs-websocket at
/// the commit in protocol.lock.json. A handler that writes <c>nullptr</c> sends <see langword="null"/>, and so does one that
/// writes a <see langword="double"/> that is infinite or not a number. A required number would make the whole message unreadable then.
/// Check the handlers again when the commit moves.
/// </remarks>
internal static class NullableFields
{
    private static readonly HashSet<string> _fields =
    [
        with(StringComparer.Ordinal),
        // RequestHandler_General.cpp GetStats: null when the request does not come from a
        // WebSocket session (vendor requests and the obs-websocket-api calls).
        "GetStats.webSocketSessionIncomingMessages",
        "GetStats.webSocketSessionOutgoingMessages",
        // Obs_ObjectHelper.cpp GetCanvasVideoSettings: every field null when
        // obs_canvas_get_video_info fails for the main canvas.
        "GetVideoSettings.fpsNumerator",
        "GetVideoSettings.fpsDenominator",
        "GetVideoSettings.baseWidth",
        "GetVideoSettings.baseHeight",
        "GetVideoSettings.outputWidth",
        "GetVideoSettings.outputHeight",
        // RequestHandler_Outputs.cpp GetOutputStatus: obs_output_get_congestion returns NaN for
        // outputs that do not measure congestion, unguarded here (GetStreamStatus guards it).
        "GetOutputStatus.outputCongestion",
        // RequestHandler_Inputs.cpp GetInputVolume and EventHandler_Inputs.cpp
        // HandleInputVolumeChanged: obs_mul_to_db(0) is negative infinity, so a silenced input
        // reports a null dB value. Null means the multiplier is 0.
        "GetInputVolume.inputVolumeDb",
        "InputVolumeChanged.inputVolumeDb",
        // RequestHandler_Inputs.cpp GetSpecialInputs: null for a channel without a device.
        "GetSpecialInputs.desktop1",
        "GetSpecialInputs.desktop2",
        "GetSpecialInputs.mic1",
        "GetSpecialInputs.mic2",
        "GetSpecialInputs.mic3",
        "GetSpecialInputs.mic4",
    ];

    /// <summary>Tells whether a field can be <see langword="null"/>.</summary>
    /// <param name="owner">The request or event.</param>
    /// <param name="field">The field.</param>
    /// <returns>Whether it can.</returns>
    public static bool CanBeNull(string owner, FieldDefinition field) =>
        field.ValueDescription.Contains("null", StringComparison.OrdinalIgnoreCase)
        || _fields.Contains($"{owner}.{field.ValueName}");
}
