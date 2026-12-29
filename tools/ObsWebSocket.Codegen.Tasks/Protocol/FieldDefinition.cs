namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>A field of a request, an answer or an event.</summary>
/// <param name="ValueName">Its name. A dot leads into an object, as in <c>keyModifiers.shift</c>.</param>
/// <param name="ValueType">Its type, such as <c>String</c> or <c>Array&lt;Object&gt;</c>.</param>
/// <param name="ValueDescription">What it holds.</param>
/// <param name="ValueRestrictions">The values it takes. Only requests say so.</param>
/// <param name="ValueOptional">Whether it can be left out. Only requests say so.</param>
/// <param name="ValueOptionalBehavior">What leaving it out does.</param>
internal sealed record FieldDefinition(
    string ValueName,
    string ValueType,
    string ValueDescription,
    string? ValueRestrictions = null,
    bool? ValueOptional = null,
    string? ValueOptionalBehavior = null
);
