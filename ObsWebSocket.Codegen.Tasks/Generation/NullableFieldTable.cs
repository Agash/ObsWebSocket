// ObsWebSocket.Codegen.Tasks/Generation/NullableFieldTable.cs
namespace ObsWebSocket.Codegen.Tasks.Generation;

/// <summary>
/// Response and event fields that obs-websocket can send as <c>null</c> although protocol.json
/// does not say so.
/// </summary>
/// <remarks>
/// protocol.json is generated from the doc comments in obs-websocket's handlers, so it records
/// what a field means and not the branches that fill it. Each entry here was read off the handler
/// at the commit pinned in protocol.lock.json. A field OBS writes as <c>nullptr</c> on some branch
/// arrives as JSON <c>null</c>, and so does a <c>double</c> that is NaN or infinite, because
/// nlohmann::json serializes non-finite numbers as <c>null</c>. A <c>required</c> value-type
/// property fails to deserialize on that <c>null</c> and takes the whole message with it, so these
/// fields are generated nullable. Recheck the handlers when the pinned commit moves.
/// </remarks>
internal static class NullableFieldTable
{
    private static readonly HashSet<string> s_fields = new(StringComparer.Ordinal)
    {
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
    };

    /// <summary>Whether <paramref name="fieldName"/> of <paramref name="messageType"/> can be null.</summary>
    public static bool CanBeNull(string? messageType, string fieldName) =>
        messageType is not null && s_fields.Contains($"{messageType}.{fieldName}");
}
