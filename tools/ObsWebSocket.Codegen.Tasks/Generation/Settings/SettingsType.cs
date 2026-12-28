namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>The settings of one kind of input, filter, transition, service or output.</summary>
/// <param name="Name">The name of the type.</param>
/// <param name="Category">What takes them.</param>
/// <param name="Kinds">The kinds that take them, the current version first.</param>
/// <param name="Sources">The files they were read from, below <c>plugins</c>.</param>
/// <param name="Description">What takes them, in a few words.</param>
/// <param name="Properties">The settings.</param>
/// <param name="Remarks">What else there is to know.</param>
internal sealed record SettingsType(
    string Name,
    SettingsCategory Category,
    IReadOnlyList<string> Kinds,
    IReadOnlyList<string> Sources,
    string Description,
    IReadOnlyList<SettingsProperty> Properties,
    string? Remarks = null
);
