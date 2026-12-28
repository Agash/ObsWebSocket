namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>How OBS stores a setting that takes one of a few known values.</summary>
internal enum SettingsValueKind
{
    /// <summary>As text.</summary>
    Text,

    /// <summary>As a number.</summary>
    Number,
}
