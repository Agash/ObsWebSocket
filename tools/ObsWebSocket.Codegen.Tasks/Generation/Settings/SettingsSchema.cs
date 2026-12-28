using System.Text.Json;

namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>The settings OBS's own sources, filters, transitions, services and outputs take, as <c>obs-settings.json</c> states them.</summary>
/// <remarks>The protocol passes these settings on without describing them, so they come from the source code of OBS.</remarks>
/// <param name="ObsStudio">The revision of OBS they were read from.</param>
/// <param name="Values">The settings that take one of a few known values.</param>
/// <param name="Settings">The settings by kind.</param>
/// <param name="Ignored">Keys the source code uses that are nobody's to set.</param>
/// <param name="Unmodeled">Kinds without settings of their own here.</param>
internal sealed record SettingsSchema(
    SettingsOrigin ObsStudio,
    IReadOnlyList<SettingsValueType> Values,
    IReadOnlyList<SettingsType> Settings,
    IReadOnlyList<IgnoredSettings> Ignored,
    IReadOnlyList<UnmodeledKind> Unmodeled
)
{
    /// <summary>Reads the schema.</summary>
    /// <param name="json">The content of <c>obs-settings.json</c>.</param>
    /// <returns>The schema.</returns>
    /// <exception cref="JsonException">The schema is not valid.</exception>
    public static SettingsSchema Parse(string json) =>
        JsonSerializer.Deserialize(json, SettingsSchemaJsonContext.Default.SettingsSchema)
        ?? throw new JsonException("The settings schema is empty.");

    /// <summary>Finds the known values a setting takes.</summary>
    /// <param name="property">The setting.</param>
    /// <returns>Its values, or <see langword="null"/> when it takes any.</returns>
    public SettingsValueType? ValuesOf(SettingsProperty property) =>
        Values.FirstOrDefault(values => values.Name == property.Type);
}
