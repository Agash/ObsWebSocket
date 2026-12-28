using System.Text.Json;

namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>One setting.</summary>
/// <param name="Key">The key OBS stores it under.</param>
/// <param name="Name">The name of the property.</param>
/// <param name="Type">Its type: one of <see cref="SettingsPropertyTypes"/> or the name of a <see cref="SettingsValueType"/>.</param>
/// <param name="Description">What it does.</param>
/// <param name="Default">What OBS uses when it is not set, where OBS says so.</param>
/// <param name="FormerDefault">What the older versions of the kind use, when that differs.</param>
/// <param name="Minimum">The smallest value the settings window of OBS offers.</param>
/// <param name="Maximum">The largest value it offers.</param>
/// <param name="Unit">The unit of a number.</param>
/// <param name="Source">The file it is read in, when that is outside the plug-in.</param>
internal sealed record SettingsProperty(
    string Key,
    string Name,
    string Type,
    string Description,
    JsonElement? Default = null,
    JsonElement? FormerDefault = null,
    double? Minimum = null,
    double? Maximum = null,
    string? Unit = null,
    string? Source = null
);
