using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>Finds the C# types of the fields of one record.</summary>
/// <param name="owner">The request or event.</param>
/// <param name="message">The name of the record.</param>
/// <param name="vocabularies">The enums that are texts on the wire.</param>
/// <param name="findings">Takes the fields without a type.</param>
internal sealed class FieldTypes(
    string owner,
    string message,
    Vocabularies vocabularies,
    Findings findings
)
{
    /// <summary>The type of a field whose shape the protocol leaves open.</summary>
    public const string FreeForm = "JsonElement";

    /// <summary>Finds the type of a field.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The type.</returns>
    public string Of(FieldDefinition field)
    {
        switch (field.ValueType)
        {
            case "String":
                return vocabularies.Of(field.ValueName)?.Name ?? "string";
            case "Boolean":
                return "bool";
            case "Number":
                return Number(field);
            case "Array<String>":
                return "IReadOnlyList<string>";
            case "Array<Object>" when ItemType(field) is { } item:
                return $"IReadOnlyList<{item}>";
            case "Array<Object>":
                findings.UnknownItems(field, owner);
                return FreeForm;
            case "Object" when ObjectType(field) is { } type:
                return type;
            case "Object" or "Any":
                findings.FreeForm(field, message);
                return FreeForm;
            default:
                findings.UnknownType(field, owner);
                return FreeForm;
        }
    }

    private string Number(FieldDefinition field)
    {
        string? type = NumberFields.TypeOf(field.ValueName);
        if (type is null)
        {
            findings.UnlistedNumber(field, owner);
        }
        else if (
            type is not "double"
            && field.ValueRestrictions?.Contains('.', StringComparison.Ordinal) is true
        )
        {
            findings.FractionListedAsWhole(field);
        }

        return type ?? "double";
    }

    private string? ObjectType(FieldDefinition field) =>
        field.ValueName switch
        {
            "inputAudioTracks" => "IReadOnlyDictionary<string, bool>",
            // OBS applies only the fields a request has, and answers with all of them.
            "sceneItemTransform" when owner.StartsWith("Set", StringComparison.Ordinal) =>
                "ObsSceneItemTransformPatch",
            "sceneItemTransform" => "ObsSceneItemTransform",
            _ => null,
        };

    private string? ItemType(FieldDefinition field) =>
        (owner, field.ValueName) switch
        {
            // Only the ID and the position.
            ("SceneItemListReindexed", "sceneItems") => "ObsSceneItemOrder",
            // Only the name, the UUID and the levels.
            ("InputVolumeMeters", "inputs") => "ObsInputVolumeMeter",
            (_, "sceneItems") => "ObsSceneItem",
            (_, "filters") => "ObsFilter",
            (_, "inputs") => "ObsInput",
            (_, "scenes") => "ObsScene",
            (_, "canvases") => "ObsCanvas",
            (_, "outputs") => "ObsOutput",
            (_, "transitions") => "ObsTransition",
            (_, "monitors") => "ObsMonitor",
            (_, "propertyItems") => "ObsPropertyItem",
            _ => null,
        };
}
