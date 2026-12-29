using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>One thing a request is about, and the fields that say which.</summary>
/// <param name="Entity">The kind of thing.</param>
/// <param name="Role">What it is in the request. A second scene is the <c>destinationScene</c>.</param>
/// <param name="Members">The members of the handle by the fields they fill.</param>
internal sealed record EntityReference(
    Entity Entity,
    string Role,
    IReadOnlyDictionary<string, string> Members
)
{
    /// <summary>Finds what a request is about.</summary>
    /// <remarks>
    /// <para>
    /// The protocol does not say that a request takes a scene. It has an optional <c>sceneName</c> and an optional
    /// <c>sceneUuid</c>, and that pair is a reference. <c>CreateInput</c> has a required <c>inputName</c>, which names
    /// something that does not exist yet.
    /// </para>
    /// <para>
    /// OBS reads the canvas only together with a name, so it belongs to the reference. So do the ID of a scene item, next
    /// to a scene, and the name of a filter, next to a source.
    /// </para>
    /// </remarks>
    /// <param name="fields">The fields of the request.</param>
    /// <returns>The references, the subject first.</returns>
    public static IReadOnlyList<EntityReference> Find(IReadOnlyList<FieldDefinition> fields)
    {
        List<EntityReference> found = [];
        foreach (FieldDefinition field in fields.Where(field => field.ValueOptional is true))
        {
            if (!field.ValueName.EndsWith("Name", StringComparison.Ordinal))
            {
                continue;
            }

            string role = field.ValueName[..^"Name".Length];
            string uuid = $"{role}Uuid";
            if (
                Entity.OfRole(role) is { } entity
                && fields.Any(other => other.ValueName == uuid && other.ValueOptional is true)
            )
            {
                EntityReference reference = new(
                    entity,
                    role,
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [field.ValueName] = "Name",
                        [uuid] = "Uuid",
                    }
                );
                found.Add(found is [] ? reference.Complete(fields) : reference);
            }
        }

        return found;
    }

    /// <summary>Adds the fields that belong to the reference besides its name and UUID.</summary>
    private EntityReference Complete(IReadOnlyList<FieldDefinition> fields)
    {
        EntityReference scoped = Has("canvasUuid") ? With("canvasUuid", "Canvas.Uuid") : this;
        if (Entity == Entity.Scene && Has("sceneItemId"))
        {
            return scoped.Inside(Entity.SceneItem, "sceneItemId");
        }

        return Entity == Entity.Source && Has("filterName")
            ? scoped.Inside(Entity.Filter, "filterName")
            : scoped;

        bool Has(string name) => fields.Any(field => field.ValueName == name);
    }

    /// <summary>Makes this the scene or source of the thing the request is really about.</summary>
    private EntityReference Inside(Entity entity, string field) =>
        new EntityReference(
            entity,
            Names.Camel(entity.Name),
            Members.ToDictionary(
                member => member.Key,
                member => $"{Entity.Name}.{member.Value}",
                StringComparer.Ordinal
            )
        ).With(field, Names.Pascal(field));

    private EntityReference With(string field, string member) =>
        this with
        {
            Members = new Dictionary<string, string>(Members, StringComparer.Ordinal)
            {
                [field] = member,
            },
        };
}
