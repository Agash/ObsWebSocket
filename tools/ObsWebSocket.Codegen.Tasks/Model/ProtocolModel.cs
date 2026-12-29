namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>The protocol in the terms of the library.</summary>
/// <param name="Groups">The requests and events by category.</param>
/// <param name="Messages">The records.</param>
/// <param name="NumberEnums">The enums that are numbers on the wire.</param>
/// <param name="TextEnums">The enums that are texts on the wire.</param>
internal sealed record ProtocolModel(
    IReadOnlyList<GroupModel> Groups,
    IReadOnlyList<Message> Messages,
    IReadOnlyList<NumberEnum> NumberEnums,
    IReadOnlyCollection<TextEnum> TextEnums
)
{
    /// <summary>Gets all events.</summary>
    public IEnumerable<EventModel> Events => Groups.SelectMany(group => group.Events);
}
