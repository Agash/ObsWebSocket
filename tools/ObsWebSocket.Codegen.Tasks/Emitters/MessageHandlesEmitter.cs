using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the handles of what an event or an answer names by its UUID.</summary>
/// <remarks>
/// They cost no request, and unlike a name they stay right when the thing is renamed. They are extensions, so they are no
/// part of the records and their values.
/// </remarks>
/// <param name="output">Takes the files.</param>
internal sealed class MessageHandlesEmitter(SourceWriter output)
{
    /// <summary>Writes the class.</summary>
    /// <param name="messages">The records.</param>
    public void Emit(IReadOnlyList<Message> messages)
    {
        IEnumerable<string> blocks = messages
            .Where(message => !message.IsSent)
            .OrderBy(message => message.Name, StringComparer.Ordinal)
            .Select(message => (message, Handles: (string[])[.. Handles(message)]))
            .Where(pair => pair.Handles is not [])
            .Select(pair => $$"""
                    extension({{pair.message.Name}} message)
                    {
                {{string.Join("\n\n", pair.Handles)}}
                    }
                """
            );
        output.Add(
            SourceWriter.Root,
            "ObsMessageHandles",
            $$"""
            /// <summary>Gets handles of what an event or an answer names, ready for the next request.</summary>
            {{SourceWriter.Generated}}
            public static class ObsMessageHandles
            {
            {{string.Join("\n\n", blocks)}}
            }
            """
        );
    }

    private static IEnumerable<string> Handles(Message message)
    {
        foreach (MessageField field in message.Fields)
        {
            if (!field.Key.EndsWith("Uuid", StringComparison.Ordinal))
            {
                continue;
            }

            string role = field.Key[..^"Uuid".Length];
            if (Entity.OfRole(role) is { } entity)
            {
                yield return Handle(
                    entity,
                    Names.Pascal(role),
                    field.IsNullable
                        ? $"message.{field.Name} is {{ Length: > 0 }} uuid ? {entity.HandleType}.FromUuid(uuid) : null"
                        : $"{entity.HandleType}.FromUuid(message.{field.Name})",
                    field.IsNullable
                );
            }
        }

        if (
            message.Find("sceneItemId") is { IsNullable: false }
            && message.Find("sceneUuid") is { IsNullable: false }
        )
        {
            yield return Handle(
                Entity.SceneItem,
                Entity.SceneItem.Name,
                "SceneItemHandle.For(SceneHandle.FromUuid(message.SceneUuid), message.SceneItemId)",
                nullable: false
            );
        }
    }

    private static string Handle(Entity entity, string name, string value, bool nullable)
    {
        string absent = nullable
            ? ", or <see langword=\"null\"/> when there is none"
            : string.Empty;
        string mark = nullable ? "?" : string.Empty;
        return $"""
                    /// <summary>Gets the {entity.Description} this is about{absent}.</summary>
                    public {entity.HandleType}{mark} {name} =>
                        {value};
            """;
    }
}
