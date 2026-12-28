namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>The known values of a setting.</summary>
/// <param name="Name">The name of the type.</param>
/// <param name="Kind">Whether OBS stores them as text or as a number.</param>
/// <param name="Description">What the setting says.</param>
/// <param name="Values">The values.</param>
internal sealed record SettingsValueType(
    string Name,
    SettingsValueKind Kind,
    string Description,
    IReadOnlyList<SettingsValue> Values
);
