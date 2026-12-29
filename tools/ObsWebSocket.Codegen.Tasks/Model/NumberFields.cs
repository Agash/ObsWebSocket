namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>Lists which numbers of the protocol are whole.</summary>
/// <remarks>
/// <para>
/// The protocol has one type for numbers, so <c>sceneItemId</c> and <c>inputVolumeMul</c> look the same in it. A rule
/// that guesses wrong would cut off a volume, so every number is listed here, and one that is not stops generation.
/// </para>
/// <para>
/// A whole number is an <see langword="int"/> when obs-websocket limits it with <c>ValidateNumber</c>. One that is copied out of
/// OBS is as wide as its C type, often <c>uint32_t</c> or <c>int64_t</c>, and a <see langword="long"/>: a value that does not fit
/// would make the whole message unreadable. Check the request handler before adding a field.
/// </para>
/// </remarks>
internal static class NumberFields
{
    /// <summary>Whole numbers that fit into 32 bits.</summary>
    private static readonly HashSet<string> _int32Fields =
    [
        with(StringComparer.Ordinal),
        // Identity and ordering.
        "sceneItemIndex",
        "filterIndex",
        "monitorIndex",
        "searchOffset",
        // Resolutions, in pixels.
        "baseWidth",
        "baseHeight",
        "outputWidth",
        "outputHeight",
        "imageWidth",
        "imageHeight",
        "imageCompressionQuality",
        // Frame rate, expressed as a fraction.
        "fpsNumerator",
        "fpsDenominator",
        // Durations and offsets that OBS reports in whole milliseconds or frames.
        "inputAudioSyncOffset",
        "sleepFrames",
        "sleepMillis",
        // Protocol version.
        "rpcVersion",
    ];

    /// <summary>Whole numbers that can exceed 32 bits.</summary>
    /// <remarks>
    /// Nothing limits the counters: <c>obs_get_total_frames</c> and its siblings return <c>uint32_t</c> and the ones of the
    /// session are <c>uint64_t</c>. At 60 frames a second a counter passes <see cref="int.MaxValue"/> after 414 days,
    /// which an OBS that never stops reaches.
    /// </remarks>
    private static readonly HashSet<string> _int64Fields =
    [
        with(StringComparer.Ordinal),
        "outputBytes",
        "outputDuration",
        "mediaCursor",
        "mediaCursorOffset",
        "mediaDuration",
        "inputKindCaps",
        // Counters, unclamped from uint32_t (frames) and uint64_t (session messages).
        "renderSkippedFrames",
        "renderTotalFrames",
        "outputSkippedFrames",
        "outputTotalFrames",
        "webSocketSessionIncomingMessages",
        "webSocketSessionOutgoingMessages",
        // A scene item id is int64_t at every point OBS touches it, and the only bound
        // obs-websocket applies is >= 0. Sequential assignment keeps real ids small, but the
        // counter they come from is restored out of the scene collection file, and a plugin can
        // choose an id outright, so neither the type nor the protocol makes 32 bits safe.
        "sceneItemId",
        // Read back out of a scene's private settings with obs_data_get_int, which is int64_t and
        // is not revalidated on the way out. Only the write side is bounded to 50..20000.
        "transitionDuration",
    ];

    /// <summary>Fractions.</summary>
    private static readonly HashSet<string> _doubleFields =
    [
        with(StringComparer.Ordinal),
        "inputVolumeMul",
        "inputVolumeDb",
        "inputAudioBalance",
        // The T-bar, 0.0 to 1.0. As an int only the two ends were reachable.
        "position",
        "transitionCursor",
        "outputCongestion",
        "cpuUsage",
        "memoryUsage",
        "availableDiskSpace",
        "activeFps",
        "averageFrameRenderTime",
    ];

    /// <summary>Finds the C# type of a number.</summary>
    /// <param name="fieldName">The name of the field.</param>
    /// <returns>The type, or <see langword="null"/> when the field is not listed.</returns>
    public static string? TypeOf(string fieldName)
    {
        if (_int32Fields.Contains(fieldName))
        {
            return "int";
        }

        if (_int64Fields.Contains(fieldName))
        {
            return "long";
        }

        return _doubleFields.Contains(fieldName) ? "double" : null;
    }
}
