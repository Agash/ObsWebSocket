using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the events of the client, their arguments, and the table that raises them.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class EventEmitter(SourceWriter output)
{
    private const string Namespace = $"{SourceWriter.Root}.Events";

    /// <summary>Writes the arguments of all events, the events and the table.</summary>
    /// <param name="events">The events.</param>
    public void Emit(IReadOnlyList<EventModel> events)
    {
        foreach (EventModel definition in events)
        {
            output.Add(Namespace, $"{definition.Name}EventArgs", Arguments(definition));
        }

        output.Add(
            SourceWriter.Root,
            "ObsWebSocketClient.Events",
            $$"""
            public sealed partial class ObsWebSocketClient
            {
            {{string.Join("\n\n", events.Select(Event))}}
            }
            """
        );
        output.Add(Namespace, "ObsEventDispatcher.Handlers", Handlers(events));
    }

    private static string Arguments(EventModel definition)
    {
        string name = $"{definition.Name}EventArgs";
        string obsolete = MessageEmitter.Obsolete(definition.Obsolete, string.Empty);
        return definition.Data is { } data
            ? $$"""
                /// <summary>What the event <c>{{definition.Name}}</c> says.</summary>
                /// <param name="eventData">What OBS sent.</param>
                {{obsolete}}{{SourceWriter.Generated}}
                public sealed class {{name}}({{data.Name}} eventData) : ObsEventArgs
                {
                    /// <summary>Gets what OBS sent.</summary>
                    public {{data.Name}} EventData { get; } = eventData;

                    /// <inheritdoc/>
                    public override JsonElement ToJsonElement() =>
                        JsonSerializer.SerializeToElement(EventData, JsonWireFormat.TypeInfoOf<{{data.Name}}>());
                }
                """
            : $"""
                /// <summary>Tells of the event <c>{definition.Name}</c>, which carries nothing.</summary>
                {obsolete}{SourceWriter.Generated}
                public sealed class {name} : ObsEventArgs;
                """;
    }

    private static string Event(EventModel definition)
    {
        string name = definition.Name;
        return $$"""
                /// <summary>{{definition.Documentation.Summary}}</summary>{{definition.Documentation.RemarksElement(
                "    "
            )}}
            {{MessageEmitter.Obsolete(
                definition.Obsolete,
                "    "
            )}}    public event EventHandler<{{name}}EventArgs>? {{name}};

                internal void On{{name}}({{name}}EventArgs e)
                {
                    {{name}}?.Invoke(this, e);
                    OnEventReceived("{{name}}", e);
                }
            """;
    }

    private static string Handlers(IReadOnlyList<EventModel> events)
    {
        IEnumerable<string> entries = events.Select(definition =>
        {
            string raise = definition switch
            {
                // Its data has another shape than the protocol says.
                { Name: "CustomEvent" } => "dispatcher.RaiseCustomEvent(message)",
                { Data: { } data } =>
                    $"dispatcher.Client.On{definition.Name}(new(Read<{data.Name}>(message)))",
                _ => $"dispatcher.Client.On{definition.Name}(new())",
            };
            return $"            [\"{definition.Name}\"] = static (dispatcher, message) => {raise},";
        });
        return $$"""
            internal sealed partial class ObsEventDispatcher
            {
            #pragma warning disable CS0618 // Deprecated events are raised too.
                private static Dictionary<string, Action<ObsEventDispatcher, EventMessage>> CreateHandlers() =>
                    new(StringComparer.Ordinal)
                    {
            {{string.Join('\n', entries)}}
                    };
            #pragma warning restore CS0618
            }
            """;
    }
}
