using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>A property of a <see cref="Message"/>.</summary>
/// <param name="Definition">The field of the protocol.</param>
/// <param name="Type">Its C# type.</param>
/// <param name="IsRequired">Whether it has to be there.</param>
/// <param name="IsNullable">Whether it can be <see langword="null"/>.</param>
internal sealed record MessageField(
    FieldDefinition Definition,
    string Type,
    bool IsRequired,
    bool IsNullable
)
{
    /// <summary>Gets the name in the protocol.</summary>
    public string Key => Definition.ValueName;

    /// <summary>Gets the name of the property.</summary>
    public string Name => Names.Pascal(Key);

    /// <summary>Gets the type of the property.</summary>
    public string PropertyType => IsNullable ? $"{Type}?" : Type;

    /// <summary>Gets a value indicating whether setting it to <see langword="null"/> is refused.</summary>
    public bool RefusesNull =>
        IsRequired
        && !IsNullable
        && (
            Type is "string" or "ObsSceneItemTransform" or "ObsSceneItemTransformPatch"
            || Type.StartsWith("IReadOnly", StringComparison.Ordinal)
        );

    /// <summary>Gets the parameter that sets it.</summary>
    public string Parameter => $"{PropertyType} {Key}";

    /// <summary>Gets the parameter that sets it, which callers may leave out when the field is optional.</summary>
    public string OptionalParameter =>
        IsRequired ? Parameter : $"{Parameter} = {(IsNullable ? "null" : "default")}";
}
