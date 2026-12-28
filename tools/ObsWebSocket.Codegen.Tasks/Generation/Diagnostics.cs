using Microsoft.CodeAnalysis;

namespace ObsWebSocket.Codegen.Tasks.Generation;

/// <summary>
/// Contains DiagnosticDescriptor constants for reporting errors and warnings during source generation.
/// </summary>
internal static class Diagnostics
{
    private const string Category = "ObsWebSocketGenerator";

    // --- General ---
    public static readonly DiagnosticDescriptor ProtocolFileNotFound = new(
        id: "OBSWSGEN001",
        title: "Protocol file not found",
        messageFormat: "Could not find the OBS WebSocket protocol.json file. Ensure it's included as AdditionalText in the project.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor ProtocolFileReadError = new(
        id: "OBSWSGEN002",
        title: "Protocol file read error",
        messageFormat: "Failed to read the OBS WebSocket protocol.json file: {0}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor ProtocolJsonParseError = new(
        id: "OBSWSGEN003",
        title: "Protocol JSON parse error",
        messageFormat: "Failed to parse the OBS WebSocket protocol.json file: {0}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor IdentifierGenerationError = new(
        id: "OBSWSGEN006",
        title: "Identifier Generation Error",
        messageFormat: "Failed to generate identifier for '{0}' in '{1}': {2}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    // --- Enums ---
    public static readonly DiagnosticDescriptor UnsupportedEnumValueType = new(
        id: "OBSWSGEN004",
        title: "Unsupported enum value type",
        messageFormat: "Enum '{0}' member '{1}' has an unsupported JSON value kind '{2}'. Only numbers are currently supported for generation.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor MixedEnumValueTypes = new(
        id: "OBSWSGEN005",
        title: "Mixed enum value types",
        messageFormat: "Enum '{0}' contains members with mixed underlying types (e.g., integer and string). Generation currently requires a consistent numeric type.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public static readonly DiagnosticDescriptor EnumUnderlyingTypeInferenceWarning = new(
        id: "OBSWSGEN007",
        title: "Enum Underlying Type Inference",
        messageFormat: "Could not determine specific underlying type (byte/int) for enum '{0}'. Defaulting to 'int'. Values: {1}.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    // --- DTOs (New) ---
    /// <summary>
    /// Reported when a type string from protocol.json (e.g., "Uuid") cannot be mapped to a known C# type.
    /// </summary>
    public static readonly DiagnosticDescriptor UnmappableTypeError = new(
        id: "OBSWSGEN008",
        title: "Unmappable protocol type",
        messageFormat: "Cannot map OBS WebSocket protocol type '{0}' to a C# type for field '{1}' in '{2}'",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error, // Error because code won't compile without a type
        isEnabledByDefault: true
    );

    /// <summary>
    /// Reported when a field type is 'Object' or 'Any', indicating a potentially complex structure.
    /// The generator maps this to JsonElement? as a fallback, which requires manual handling by the user.
    /// </summary>
    public static readonly DiagnosticDescriptor NestedObjectNotSupportedWarning = new(
        id: "OBSWSGEN009",
        title: "Nested object mapping limited",
        messageFormat: "Field '{0}' in '{1}' is of type 'Object' or 'Any'. Mapping to 'System.Text.Json.JsonElement?'. Manual handling or further generation required for strong typing.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning, // Warning as JsonElement is usable but not ideal
        isEnabledByDefault: true
    );

    /// <summary>
    /// Reported when an 'Array&lt;T&gt;' type is encountered, but the inner type 'T' cannot be determined.
    /// The generator maps this to List&lt;JsonElement&gt; as a fallback.
    /// </summary>
    public static readonly DiagnosticDescriptor ArrayItemTypeUnknownWarning = new(
        id: "OBSWSGEN010",
        title: "Array item type unknown",
        messageFormat: "Could not determine item type for array field '{0}' in '{1}' from type string '{2}'. Map it to a stub; List<JsonElement> has no MessagePack formatter in most resolver chains and the message becomes unreadable on that transport.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    /// <summary>
    /// Reported when the protocol defines a <c>Number</c> field the numeric table does not
    /// classify. The field still maps to <c>double</c>, which is the safe fallback, but a whole
    /// number field left unclassified reaches callers as a floating point value.
    /// </summary>
    public static readonly DiagnosticDescriptor UnclassifiedNumberField = new(
        id: "OBSWSGEN012",
        title: "Unclassified Number field",
        messageFormat: "Number field '{0}' in '{1}' is not listed in NumericFieldTable. Classify it deliberately: whole numbers reach callers as floating point otherwise.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    /// <summary>
    /// Reported when a field the numeric table calls a whole number carries a protocol restriction
    /// written with a decimal point. The restriction is the protocol stating the field is
    /// fractional, so the classification is wrong and the value would be truncated on the wire.
    /// </summary>
    public static readonly DiagnosticDescriptor FractionalFieldClassifiedAsWhole = new(
        id: "OBSWSGEN013",
        title: "Whole-number field has a fractional restriction",
        messageFormat: "Number field '{0}' is listed as a whole number but the protocol restricts it to '{1}', which is fractional. Move it to the double set.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    /// <summary>
    /// Reported when the protocol declares a string-valued enum that no field cites in its description or is
    /// named after, so its fields would be generated as plain strings.
    /// </summary>
    public static readonly DiagnosticDescriptor UnmappedStringEnum = new(
        id: "OBSWSGEN014",
        title: "Unmapped string enum",
        messageFormat: "The protocol declares string-valued enum '{0}' but no field cites it or is named after it, so its fields stay strings",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    /// <summary>Reported when two vocabularies claim the same field name.</summary>
    public static readonly DiagnosticDescriptor ConflictingStringEnum = new(
        id: "OBSWSGEN015",
        title: "Field claimed by two vocabularies",
        messageFormat: "Field '{0}' carries '{1}' in one place and '{2}' in another",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    /// <summary>
    /// Reported when a request or event lists a vocabulary in its description but has no single field to carry it.
    /// </summary>
    public static readonly DiagnosticDescriptor UnplacedVocabulary = new(
        id: "OBSWSGEN016",
        title: "Vocabulary with no field",
        messageFormat: "'{0}' lists OBS_* values in its description, but none of its fields is clearly the one carrying them",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    /// <summary>
    /// Informational diagnostic reported when an optional field that is a value type (struct) is generated as a nullable value type.
    /// </summary>
    public static readonly DiagnosticDescriptor OptionalValueTypeWarning = new(
        id: "OBSWSGEN011",
        title: "Optional value type",
        messageFormat: "Field '{0}' in '{1}' is an optional value type '{2}'. It will be generated as nullable '{2}?'.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Info, // Info, as this is expected and correct behavior
        isEnabledByDefault: true
    );
}
