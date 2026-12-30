using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the requests about one thing, such as <c>client.Scene("Intro")</c>, whose handle says which.</summary>
/// <remarks>
/// They are types of their own, not overloads in the groups: <c>M(new(...))</c> would fit both the data and the handle.
/// </remarks>
/// <param name="output">Takes the files.</param>
internal sealed class OperationsEmitter(SourceWriter output)
{
    /// <summary>Writes the types and the methods of the client that lead to them.</summary>
    /// <param name="groups">The groups with the requests.</param>
    public void Emit(IReadOnlyList<GroupModel> groups)
    {
        (GroupModel Group, RequestModel Request)[] requests =
        [
            .. groups
                .SelectMany(group => group.Requests.Select(request => (group, request)))
                .Where(pair => pair.request.Entities is not [])
                .OrderBy(pair => pair.request.Name, StringComparer.Ordinal),
        ];
        Entity[] entities =
        [
            .. requests
                .Select(pair => pair.Request.Entities[0].Entity)
                .Distinct()
                .OrderBy(entity => entity.Name, StringComparer.Ordinal),
        ];
        foreach (Entity entity in entities)
        {
            Emit(entity, [.. requests.Where(pair => pair.Request.Entities[0].Entity == entity)]);
        }

        IEnumerable<string> methods = entities.Select(entity => $$"""
                /// <summary>Gets the requests about one {{entity.Description}}.</summary>
                /// <param name="handle">Which one. A name converts to it.</param>
                /// <returns>The requests.</returns>
                public {{entity.OperationsType}} {{entity.Name}}({{entity.HandleType}} handle)
                {
                    ArgumentNullException.ThrowIfNull(handle);
                    return new(this, handle);
                }
            """
        );
        output.Add(
            SourceWriter.Root,
            "ObsWebSocketClient.Operations",
            $$"""
            public sealed partial class ObsWebSocketClient
            {
            {{string.Join("\n\n", methods)}}
            }
            """
        );
    }

    private static string Request(GroupModel group, RequestModel request, string shortName)
    {
        Message data = request.Data
            ?? throw new InvalidOperationException(
                $"{request.Name} refers to something and has no data."
            );
        Dictionary<string, string> arguments = [with(StringComparer.Ordinal)];
        foreach ((string field, string member) in request.Entities[0].Members)
        {
            arguments.Add(field, $"handle.{member}");
        }

        List<string> required = [];
        List<string> documentation = [];
        List<string> checks = [];
        foreach (EntityReference other in request.Entities.Skip(1))
        {
            required.Add($"{other.Entity.HandleType} {other.Role}");
            documentation.Add(
                $"    /// <param name=\"{other.Role}\">The other {other.Entity.Description}.</param>"
            );
            checks.Add($"        ArgumentNullException.ThrowIfNull({other.Role});\n");
            foreach ((string field, string member) in other.Members)
            {
                arguments.Add(field, $"{other.Role}.{member}");
            }
        }

        MessageField[] fields =
        [
            .. data
                .Fields.Where(field => !arguments.ContainsKey(field.Key))
                .OrderByDescending(field => field.IsRequired),
        ];
        documentation.AddRange(
            fields.Select(field =>
                $"    /// <param name=\"{field.Key}\">{new Documentation(field.Definition.ValueDescription).Summary}</param>"
            )
        );
        string parameters = string.Join(
            ",\n        ",
            [
                .. required,
                .. fields.Select(field => field.Parameter),
                "CancellationToken cancellationToken = default",
            ]
        );
        string values = string.Join(
            ",\n                ",
            data.Fields.Select(field =>
                $"{field.Key}: {arguments.GetValueOrDefault(field.Key, field.Key)}"
            )
        );
        string result = request.Answer is null ? "Task" : $"Task<{request.Answer.Name}>";
        string returns = request.Answer is null
            ? "A task that ends when OBS has answered."
            : "What OBS answers.";
        string call = $"""
            client.{group.Name}.{request.Name}Async(
                        new {data.Name}(
                            {values}
                        ),
                        cancellationToken
                    );
            """;
        string body = checks is []
            ? $" =>\n        {call}"
            : $"\n    {{\n{string.Concat(checks)}        return {call}\n    }}";
        return $"""
                /// <summary>{request.Documentation.Summary}</summary>{request.Documentation.With(
                $"Sends <c>{request.Name}</c>."
            ).RemarksElement("    ")}
            {string.Join(
                '\n',
                [
                    .. documentation,
                    "    /// <param name=\"cancellationToken\">Stops waiting for the answer.</param>",
                ]
            )}
                /// <returns>{returns}</returns>
                /// <exception cref="ObsWebSocketRequestException">OBS refused the request.</exception>
                /// <exception cref="ObsWebSocketNotConnectedException">There is no connection.</exception>
            {MessageEmitter.Obsolete(request.Obsolete, "    ")}    public {result} {shortName}Async(
                    {parameters}
                ){body}
            """;
    }

    private void Emit(
        Entity entity,
        IReadOnlyList<(GroupModel Group, RequestModel Request)> requests
    )
    {
        IReadOnlyDictionary<string, string> names = entity.ShortNames(
            requests.Select(pair => pair.Request.Name)
        );
        output.Add(
            SourceWriter.Root,
            entity.OperationsType,
            $$"""
            /// <summary>The requests about one {{entity.Description}}.</summary>
            /// <param name="client">The client.</param>
            /// <param name="handle">The {{entity.Description}}.</param>
            {{SourceWriter.Accessor}}
            public readonly partial struct {{entity.OperationsType}}(ObsWebSocketClient client, {{entity.HandleType}} handle)
            {
                /// <summary>Gets the {{entity.Description}}.</summary>
                public {{entity.HandleType}} Handle => handle;

            {{string.Join(
                "\n\n",
                requests.Select(pair => Request(pair.Group, pair.Request, names[pair.Request.Name]))
            )}}
            }
            """
        );
    }
}
