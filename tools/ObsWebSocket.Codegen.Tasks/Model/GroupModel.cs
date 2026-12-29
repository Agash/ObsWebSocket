namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>The requests and events of one category.</summary>
/// <param name="Category">The category, such as <c>scene items</c>.</param>
/// <param name="Requests">Its requests.</param>
/// <param name="Events">Its events.</param>
internal sealed record GroupModel(
    string Category,
    IReadOnlyList<RequestModel> Requests,
    IReadOnlyList<EventModel> Events
)
{
    /// <summary>Gets the name, such as <c>SceneItems</c>.</summary>
    public string Name => Names.PascalWords(Category);
}
