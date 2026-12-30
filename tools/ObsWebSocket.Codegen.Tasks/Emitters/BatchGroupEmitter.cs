using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the groups of the batch builder, such as <c>batch.Scenes</c>.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class BatchGroupEmitter(SourceWriter output)
{
    /// <summary>Writes the groups and the properties that lead to them.</summary>
    /// <param name="groups">The groups.</param>
    public void Emit(IReadOnlyList<GroupModel> groups)
    {
        GroupModel[] used = [.. groups.Where(group => group.Requests is not [])];
        foreach (GroupModel group in used)
        {
            output.Add(
                SourceWriter.Root,
                $"{group.Name}BatchGroup",
                $$"""
                /// <summary>Adds requests about {{group.Category}} to a batch.</summary>
                /// <param name="builder">The batch.</param>
                {{SourceWriter.Accessor}}
                public readonly struct {{group.Name}}BatchGroup(ObsBatchBuilder builder)
                {
                {{string.Join("\n\n", group.Requests.Select(Request))}}
                }
                """
            );
        }

        IEnumerable<string> properties = used.Select(group => $"""
                /// <summary>Gets the requests about {group.Category}.</summary>
                public {group.Name}BatchGroup {group.Name} => new(this);
            """
        );
        output.Add(
            SourceWriter.Root,
            "ObsBatchBuilder.Groups",
            $$"""
            public sealed partial class ObsBatchBuilder
            {
            {{string.Join("\n\n", properties)}}
            }
            """
        );
    }

    private static string Request(RequestModel request)
    {
        string data = request.Data is null
            ? string.Empty
            : "\n    /// <param name=\"requestData\">What the request takes.</param>";
        string parameter = request.Data is null ? string.Empty : $"{request.Data.Name} requestData";
        string create = request.Data is null
            ? $"new ObsRequest(\"{request.Name}\")"
            : $"ObsRequest.Create(\"{request.Name}\", requestData)";
        string result = request.Answer is null ? "BatchRef" : $"BatchRef<{request.Answer.Name}>";
        return $"""
                /// <summary>{request.Documentation.Summary}</summary>{request.Documentation.RemarksElement(
                "    "
            )}{data}
                /// <returns>A reference to its result.</returns>
            {MessageEmitter.Obsolete(
                request.Obsolete,
                "    "
            )}    public {result} {request.Name}({parameter}) =>
                    new(builder.Add({create}).Index);
            """;
    }
}
