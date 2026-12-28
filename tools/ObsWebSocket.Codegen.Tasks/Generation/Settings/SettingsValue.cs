using System.Text.Json;

namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>One known value of a setting.</summary>
/// <param name="Name">The name of the member.</param>
/// <param name="Value">What OBS stores.</param>
/// <param name="Description">What it means.</param>
internal sealed record SettingsValue(string Name, JsonElement Value, string Description);
