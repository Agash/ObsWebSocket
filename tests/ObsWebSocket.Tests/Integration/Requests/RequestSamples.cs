namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests of the protocol, and how the tests send each.</summary>
internal static class RequestSamples
{
    /// <summary>Gets the requests that <see cref="EveryRequestTests"/> sends.</summary>
    public static IReadOnlyDictionary<string, RequestSample> All { get; } =
        new[]
        {
            ConfigSamples.All,
            FilterSamples.All,
            GeneralSamples.All,
            InputSamples.All,
            OutputSamples.All,
            SceneItemSamples.All,
            SceneSamples.All,
            TransitionSamples.All,
        }
            .SelectMany(samples => samples)
            .ToDictionary(sample => sample.RequestType, StringComparer.Ordinal);

    /// <summary>Gets the requests that need more around them, with the tests that send them.</summary>
    public static IReadOnlyDictionary<string, string> SentElsewhere { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CreateProfile"] = nameof(LiveConfigTests),
            ["SetCurrentProfile"] = nameof(LiveConfigTests),
            ["RemoveProfile"] = nameof(LiveConfigTests),
            ["Sleep"] = nameof(LiveBatchTests),
            ["StartRecord"] = nameof(LiveRecordTests),
            ["StopRecord"] = nameof(LiveRecordTests),
            ["ToggleRecord"] = nameof(LiveRecordTests),
            ["PauseRecord"] = nameof(LiveRecordTests),
            ["ResumeRecord"] = nameof(LiveRecordTests),
            ["ToggleRecordPause"] = nameof(LiveRecordTests),
            ["SplitRecordFile"] = nameof(LiveRecordTests),
            ["CreateRecordChapter"] = nameof(LiveRecordTests),
            ["SetCurrentSceneTransitionSettings"] = nameof(LiveSettingsTests),
        };

    /// <summary>Gets the requests that no test sends, with the reasons.</summary>
    public static IReadOnlyDictionary<string, string> NotSent { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CreateSceneCollection"] = "The protocol has no request that removes it again.",
            ["StartStream"] = "It would go live.",
            ["ToggleStream"] = "It would go live.",
            ["StartReplayBuffer"] = "OBS crashed when it stopped again (#25).",
            ["ToggleReplayBuffer"] = "OBS crashed when it stopped again (#25).",
            ["StartVirtualCam"] = "Other plug-ins react to it, and one of them took OBS down.",
            ["ToggleVirtualCam"] = "Other plug-ins react to it, and one of them took OBS down.",
        };
}
