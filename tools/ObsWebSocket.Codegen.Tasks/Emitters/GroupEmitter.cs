using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the groups of the client, such as <c>client.Scenes</c>, with the requests and events of a category.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class GroupEmitter(SourceWriter output)
{
    /// <summary>Writes a group.</summary>
    /// <param name="group">The group.</param>
    public void Emit(GroupModel group) =>
        output.Add(
            SourceWriter.Root,
            $"{group.Name}Group",
            $$"""
            /// <summary>The requests and events of OBS about {{group.Category}}.</summary>
            /// <param name="client">The client.</param>
            {{SourceWriter.Accessor}}
            public readonly partial struct {{group.Name}}Group(ObsWebSocketClient client)
            {
            {{string.Join(
                "\n\n",
                [.. group.Requests.Where(request => !request.IsOnlyInBatches).Select(Request), .. group.Events.SelectMany(Event)]
            )}}
            }
            """
        );

    /// <summary>Writes the properties of the client that lead to the groups.</summary>
    /// <param name="groups">The groups.</param>
    public void EmitClient(IReadOnlyList<GroupModel> groups)
    {
        IEnumerable<string> properties = groups.Select(group => $"""
                /// <summary>Gets the requests and events about {group.Category}.</summary>
                public {group.Name}Group {group.Name} => new(this);
            """
        );
        output.Add(
            SourceWriter.Root,
            "ObsWebSocketClient.Groups",
            $$"""
            public sealed partial class ObsWebSocketClient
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
        string parameter = request.Data is null
            ? string.Empty
            : $"{request.Data.Name} requestData, ";
        string create = request.Data is null
            ? $"new ObsRequest(\"{request.Name}\")"
            : $"ObsRequest.Create(\"{request.Name}\", requestData)";
        (string result, string call) = request.Answer is null
            ? ("Task", "CallAsync")
            : ($"Task<{request.Answer.Name}>", $"CallAsync<{request.Answer.Name}>");
        string returns = request.Answer is null
            ? "A task that ends when OBS has answered."
            : "What OBS answers.";
        return $"""
                /// <summary>{request.Documentation.Summary}</summary>{request.Documentation.RemarksElement(
                "    "
            )}{data}
                /// <param name="cancellationToken">Stops waiting for the answer.</param>
                /// <returns>{returns}</returns>
                /// <exception cref="ObsWebSocketRequestException">OBS refused the request.</exception>
                /// <exception cref="ObsWebSocketNotConnectedException">There is no connection.</exception>
            {MessageEmitter.Obsolete(
                request.Obsolete,
                "    "
            )}    public {result} {request.Name}Async({parameter}CancellationToken cancellationToken = default) =>
                    client.{call}({create}, cancellationToken: cancellationToken);
            """;
    }

    // The group is a struct that the property makes anew, so the events add and remove on the client.
    private static IEnumerable<string> Event(EventModel definition)
    {
        string name = definition.Name;
        string documentation = $"""
                /// <summary>{definition.Documentation.Summary}</summary>{definition.Documentation.RemarksElement(
                "    "
            )}
            """;
        string obsolete = MessageEmitter.Obsolete(definition.Obsolete, "    ");
        yield return $$"""
            {{documentation}}
            {{obsolete}}    public event EventHandler<{{name}}EventArgs>? {{name}}
                {
                    add => client.{{name}} += value;
                    remove => client.{{name}} -= value;
                }
            """;
        yield return $$"""
            {{documentation}}
                /// <param name="capacity">How many events wait at most. When there are more, the oldest is dropped.</param>
                /// <param name="cancellationToken">Ends the sequence.</param>
                /// <returns>The events from now on.</returns>
            {{obsolete}}    public IAsyncEnumerable<{{name}}EventArgs> {{name}}Stream(
                    int capacity = EventSequence.DefaultCapacity,
                    CancellationToken cancellationToken = default
                )
                {
                    ObsWebSocketClient source = client;
                    return EventSequence.ReadAsync<{{name}}EventArgs>(
                        "{{name}}",
                        handler => source.{{name}} += handler,
                        handler => source.{{name}} -= handler,
                        capacity,
                        source.Metrics,
                        cancellationToken
                    );
                }
            """;
    }
}
