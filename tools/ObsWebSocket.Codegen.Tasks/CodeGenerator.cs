using ObsWebSocket.Codegen.Tasks.Emitters;
using ObsWebSocket.Codegen.Tasks.Model;
using ObsWebSocket.Codegen.Tasks.Protocol;
using ObsWebSocket.Codegen.Tasks.Settings;

namespace ObsWebSocket.Codegen.Tasks;

/// <summary>Makes the sources of the library.</summary>
internal static class CodeGenerator
{
    /// <summary>Makes the sources.</summary>
    /// <param name="protocol">The protocol.</param>
    /// <param name="settings">The settings of OBS's own sources and filters.</param>
    /// <param name="findings">Takes what cannot be decided.</param>
    /// <returns>The content of the files by their paths.</returns>
    public static IReadOnlyDictionary<string, string> Generate(
        ProtocolDefinition protocol,
        SettingsSchema settings,
        Findings findings
    )
    {
        ProtocolModel model = new ProtocolModelBuilder(
            ProtocolAmendments.Apply(protocol),
            findings
        ).Build();
        SourceWriter output = new();

        foreach (NumberEnum definition in model.NumberEnums)
        {
            new NumberEnumEmitter(output).Emit(definition);
        }

        foreach (TextEnum definition in model.TextEnums)
        {
            new TextEnumEmitter(output).Emit(definition);
        }

        foreach (Message message in model.Messages)
        {
            new MessageEmitter(output).Emit(message);
        }

        GroupEmitter groups = new(output);
        groups.EmitClient(model.Groups);
        foreach (GroupModel group in model.Groups)
        {
            groups.Emit(group);
        }

        new BatchGroupEmitter(output).Emit(model.Groups);
        new OperationsEmitter(output).Emit(model.Groups);
        new MessageHandlesEmitter(output).Emit(model.Messages);
        new EventEmitter(output).Emit([.. model.Events]);
        new SerializationEmitter(output).Emit(model.Messages);
        new SettingsEmitter(output, settings).Emit();
        return output.Files;
    }
}
