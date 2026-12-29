using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks;

/// <summary>Collects what generation cannot decide by itself.</summary>
/// <remarks>An error stops generation. A refresh of the protocol is what usually causes one.</remarks>
internal sealed class Findings
{
    private readonly List<Finding> _all = [];

    /// <summary>Gets the findings.</summary>
    public IReadOnlyList<Finding> All => _all;

    /// <summary>Gets a value indicating whether there is an error.</summary>
    public bool HasErrors => _all.Exists(finding => finding.IsError);

    /// <summary>Notes a field with a type the protocol did not have before.</summary>
    /// <param name="field">The field.</param>
    /// <param name="owner">The request or event.</param>
    public void UnknownType(FieldDefinition field, string owner) =>
        Error(
            "OBSWSGEN008",
            $"There is no C# type for '{field.ValueType}', the type of '{field.ValueName}' in '{owner}'"
        );

    /// <summary>Notes a field without a type of its own, which callers read as JSON.</summary>
    /// <param name="field">The field.</param>
    /// <param name="owner">The request or event.</param>
    public void FreeForm(FieldDefinition field, string owner) =>
        _all.Add(
            new(
                "OBSWSGEN009",
                IsError: false,
                $"'{field.ValueName}' in '{owner}' is of type '{field.ValueType}' and becomes a JsonElement. Give it a type if its shape is known"
            )
        );

    /// <summary>Notes a list of objects whose type is not known.</summary>
    /// <param name="field">The field.</param>
    /// <param name="owner">The request or event.</param>
    public void UnknownItems(FieldDefinition field, string owner) =>
        Error(
            "OBSWSGEN010",
            $"The type of the items of '{field.ValueName}' in '{owner}' is not known. Write one and add it to FieldTypes"
        );

    /// <summary>Notes a number that is not listed as whole or fractional.</summary>
    /// <param name="field">The field.</param>
    /// <param name="owner">The request or event.</param>
    public void UnlistedNumber(FieldDefinition field, string owner) =>
        Error(
            "OBSWSGEN012",
            $"The number '{field.ValueName}' in '{owner}' is not in NumberFields. Look up its type in the handler and add it"
        );

    /// <summary>Notes a number listed as whole although the protocol restricts it to a fraction.</summary>
    /// <param name="field">The field.</param>
    public void FractionListedAsWhole(FieldDefinition field) =>
        Error(
            "OBSWSGEN013",
            $"The number '{field.ValueName}' is listed as whole, but the protocol restricts it to '{field.ValueRestrictions}'"
        );

    /// <summary>Notes an enum of texts that no field takes.</summary>
    /// <param name="enumType">The enum.</param>
    public void UnusedVocabulary(string enumType) =>
        Error(
            "OBSWSGEN014",
            $"No field names the enum '{enumType}' or is named like it, so its fields would stay text"
        );

    /// <summary>Notes a field that two enums claim.</summary>
    /// <param name="field">The name of the field.</param>
    /// <param name="first">One enum.</param>
    /// <param name="second">The other.</param>
    public void ConflictingVocabularies(string field, string first, string second) =>
        Error("OBSWSGEN015", $"'{field}' takes '{first}' in one place and '{second}' in another");

    /// <summary>Notes a list of values in a description that fits no field.</summary>
    /// <param name="owner">The request or event.</param>
    public void UnplacedVocabulary(string owner) =>
        Error(
            "OBSWSGEN016",
            $"The description of '{owner}' lists OBS_* values, but it is not clear which field takes them"
        );

    private void Error(string code, string message) => _all.Add(new(code, IsError: true, message));
}
