using ObsWebSocket.Codegen.Tasks.Emitters;
using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>Turns the definition of the protocol into the terms of the library.</summary>
/// <param name="protocol">The definition.</param>
/// <param name="findings">Takes what cannot be decided.</param>
internal sealed class ProtocolModelBuilder(ProtocolDefinition protocol, Findings findings)
{
    private readonly Vocabularies _vocabularies = new(protocol, findings);
    private readonly List<Message> _messages = [];

    /// <summary>Builds the model.</summary>
    /// <returns>The model.</returns>
    public ProtocolModel Build()
    {
        ILookup<string, RequestModel> requests = protocol.Requests.ToLookup(
            request => request.Category,
            Request,
            StringComparer.Ordinal
        );
        ILookup<string, EventModel> events = protocol.Events.ToLookup(
            definition => definition.Category,
            Event,
            StringComparer.Ordinal
        );
        return new(
            [
                .. requests
                    .Select(group => group.Key)
                    .Union(events.Select(group => group.Key), StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .Select(category => new GroupModel(
                        category,
                        [.. requests[category]],
                        [.. events[category]]
                    )),
            ],
            _messages,
            [
                .. protocol
                    .Enums.Where(definition => !Vocabularies.IsText(definition))
                    .Select(NumberEnum.From),
            ],
            _vocabularies.Enums
        );
    }

    /// <summary>Documents a request or event, with its version unless the first one of the protocol has it.</summary>
    private static Documentation Describe(string description, string version) =>
        version is "5.0.0"
            ? new(description)
            : new Documentation(description).With($"Needs obs-websocket {version}.");

    private RequestModel Request(RequestDefinition request)
    {
        Documentation documentation = Describe(request.Description, request.InitialVersion);
        string? obsolete = request.Deprecated ? documentation.Deprecation : null;
        return new(
            request.RequestType,
            documentation,
            obsolete,
            Add(
                request.RequestType,
                request.RequestFields,
                new(
                    Message.Requests,
                    $"{request.RequestType}RequestData",
                    $"What the request <c>{request.RequestType}</c> takes.",
                    obsolete,
                    []
                )
            ),
            Add(
                request.RequestType,
                request.ResponseFields,
                new(
                    Message.Responses,
                    $"{request.RequestType}ResponseData",
                    $"What OBS answers to the request <c>{request.RequestType}</c>.",
                    obsolete,
                    []
                )
            ),
            EntityReference.Find(request.RequestFields)
        );
    }

    private EventModel Event(EventDefinition definition)
    {
        Documentation documentation = Describe(definition.Description, definition.InitialVersion);
        string? obsolete = definition.Deprecated ? documentation.Deprecation : null;
        return new(
            definition.EventType,
            documentation.With(
                $"OBS sends it with the subscription <see cref=\"EventSubscription.{definition.EventSubscription}\"/>."
            ),
            obsolete,
            Add(
                definition.EventType,
                definition.DataFields,
                new(
                    Message.Events,
                    $"{definition.EventType}Payload",
                    $"What the event <c>{definition.EventType}</c> carries.",
                    obsolete,
                    []
                )
            )
        );
    }

    /// <summary>Adds a record with its fields, unless it has none.</summary>
    /// <param name="owner">The request or event.</param>
    /// <param name="definitions">The fields. Those of an object inside have its name and a dot before theirs.</param>
    /// <param name="message">The record, without its fields.</param>
    /// <returns>The record.</returns>
    private Message? Add(string owner, IReadOnlyList<FieldDefinition> definitions, Message message)
    {
        if (definitions is [])
        {
            return null;
        }

        FieldTypes types = new(owner, message.Name, _vocabularies, findings);
        message = message with
        {
            Fields =
            [
                .. definitions
                    .Where(field => !field.ValueName.Contains('.', StringComparison.Ordinal))
                    .Select(field =>
                        Field(owner, message, field, Nested(field, definitions) ?? types.Of(field))
                    ),
            ],
        };
        _messages.Add(message);
        return message;

        string? Nested(FieldDefinition field, IReadOnlyList<FieldDefinition> all)
        {
            string prefix = $"{field.ValueName}.";
            return Add(
                owner,
                [
                    .. all.Where(inner =>
                            inner.ValueName.StartsWith(prefix, StringComparison.Ordinal)
                        )
                        .Select(inner =>
                            inner with
                            {
                                ValueName = inner.ValueName[prefix.Length..],
                            }
                        ),
                ],
                new(
                    message.Namespace,
                    Names.Pascal(field.ValueName),
                    new Documentation(field.ValueDescription).Summary,
                    message.Obsolete,
                    []
                )
            )?.Name;
        }
    }

    private MessageField Field(
        string owner,
        Message message,
        FieldDefinition definition,
        string type
    )
    {
        if (message.IsSent)
        {
            bool optional = definition.ValueOptional is true;
            return new(definition, type, IsRequired: !optional, IsNullable: optional);
        }

        // A value OBS adds later reads as the first member, so an enum is never null.
        if (_vocabularies.Of(definition.ValueName) is not null)
        {
            return new(definition, type, IsRequired: false, IsNullable: false);
        }

        bool nullable = type is FieldTypes.FreeForm || NullableFields.CanBeNull(owner, definition);
        return new(definition, type, IsRequired: !nullable, IsNullable: nullable);
    }
}
