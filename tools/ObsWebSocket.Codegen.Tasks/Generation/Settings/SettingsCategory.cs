namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>What in OBS takes the settings.</summary>
internal enum SettingsCategory
{
    /// <summary>An input.</summary>
    Input,

    /// <summary>A filter on a source.</summary>
    Filter,

    /// <summary>A scene transition.</summary>
    Transition,

    /// <summary>The service a stream goes to.</summary>
    StreamService,

    /// <summary>An output.</summary>
    Output,
}
