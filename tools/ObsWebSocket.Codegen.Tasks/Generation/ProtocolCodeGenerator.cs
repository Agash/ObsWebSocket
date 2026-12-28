using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using ObsWebSocket.Codegen.Tasks.Generation.Settings;

namespace ObsWebSocket.Codegen.Tasks.Generation;

internal static class ProtocolCodeGenerator
{
    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public static (
        IReadOnlyDictionary<string, string> Sources,
        IReadOnlyList<Diagnostic> Diagnostics
    ) Generate(string protocolJson, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrEmpty(protocolJson);

        ProtocolDefinition? protocol = JsonSerializer.Deserialize<ProtocolDefinition>(
            protocolJson,
            s_jsonOptions
        );
        if (protocol is null)
        {
            GenerationContext unread = new();
            unread.ReportDiagnostic(
                Diagnostic.Create(
                    Diagnostics.ProtocolJsonParseError,
                    Location.None,
                    "Deserialization returned null."
                )
            );
            return (unread.Sources, unread.Diagnostics);
        }

        ProtocolAmendments.Apply(protocol);
        GenerationContext context = new(new ProtocolEnums(protocol));
        ReportEnumLinks(context);
        Emitter.PreGenerateNestedDtos(context, protocol);
        Emitter.GenerateEnums(context, protocol);
        Emitter.GenerateRequestDtos(context, protocol);
        Emitter.GenerateResponseDtos(context, protocol);
        Emitter.GeneratePayloadSchema(context, protocol);
        Emitter.GenerateClientExtensions(context, protocol);
        Emitter.GenerateHandleOverloads(context, protocol);
        Emitter.GeneratePayloadHandles(context, protocol);
        Emitter.GenerateFreeFormFieldReaders(context, protocol);
        Emitter.GenerateEventPayloads(context, protocol);
        Emitter.GenerateEventArgs(context, protocol);
        Emitter.GenerateClientEventInfrastructure(context, protocol);
        Emitter.GenerateEventStreams(context, protocol);
        Emitter.GenerateBatchBuilder(context, protocol);
        Emitter.GenerateJsonSerializerContext(context, protocol);

        new SettingsEmitter(context, SettingsSchema.Parse(settingsJson)).Emit();

        return (context.Sources, context.Diagnostics);
    }

    /// <summary>
    /// Fails the build when a vocabulary the protocol defines cannot be placed on its fields, so a protocol refresh
    /// that changes how a vocabulary is stated is noticed rather than leaving its fields as strings.
    /// </summary>
    private static void ReportEnumLinks(SourceProductionContext context)
    {
        foreach (string enumType in context.Enums.UnlinkedDeclared)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(Diagnostics.UnmappedStringEnum, Location.None, enumType)
            );
        }

        foreach ((string field, string first, string second) in context.Enums.Conflicts)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    Diagnostics.ConflictingStringEnum,
                    Location.None,
                    field,
                    first,
                    second
                )
            );
        }

        foreach (string owner in context.Enums.UnplacedVocabularies)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(Diagnostics.UnplacedVocabulary, Location.None, owner)
            );
        }
    }
}
