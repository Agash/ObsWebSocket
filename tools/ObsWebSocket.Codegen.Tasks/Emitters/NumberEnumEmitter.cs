using ObsWebSocket.Codegen.Tasks.Model;
using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the enums that are numbers on the wire.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class NumberEnumEmitter(SourceWriter output)
{
    /// <summary>Writes an enum.</summary>
    /// <param name="definition">The enum.</param>
    public void Emit(NumberEnum definition) =>
        output.Add(
            $"{SourceWriter.Root}.Protocol",
            definition.Name,
            $$"""
            /// <summary>The values of <c>{{definition.Name}}</c> in the protocol.</summary>
            {{(definition.IsFlags ? "[Flags]\n" : string.Empty)}}{{SourceWriter.GeneratedEnum}}
            public enum {{definition.Name}} : {{definition.UnderlyingType}}
            {
            {{string.Join("\n\n", definition.Members.Select(Member))}}
            }
            """
        );

    private static string Member(EnumMemberDefinition member)
    {
        Documentation documentation = new(member.Description);
        string obsolete = member.Deprecated
            ? $"\n    [Obsolete(\"{documentation.Deprecation}\")]"
            : string.Empty;
        return $"""
                /// <summary>{documentation.Summary}</summary>{documentation.RemarksElement(
                "    "
            )}{obsolete}
                {member.EnumIdentifier} = {member.ValueText},
            """;
    }
}
