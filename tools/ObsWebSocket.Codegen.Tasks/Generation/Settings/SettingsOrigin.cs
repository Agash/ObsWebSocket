namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>The revision of OBS the settings were read from.</summary>
/// <param name="Repository">The address of the repository.</param>
/// <param name="Commit">The commit.</param>
internal sealed record SettingsOrigin(string Repository, string Commit);
