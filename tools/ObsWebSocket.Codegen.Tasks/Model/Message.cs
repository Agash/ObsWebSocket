namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>A record of the library: the data of a request, an answer or an event, or an object inside one.</summary>
/// <param name="Namespace">Its namespace.</param>
/// <param name="Name">Its name.</param>
/// <param name="Summary">What it is, as documentation XML.</param>
/// <param name="Obsolete">Why it should not be used, if so.</param>
/// <param name="Fields">Its properties.</param>
internal sealed record Message(
    string Namespace,
    string Name,
    string Summary,
    string? Obsolete,
    IReadOnlyList<MessageField> Fields
)
{
    /// <summary>The namespace of the data of requests.</summary>
    public const string Requests = "ObsWebSocket.Core.Protocol.Requests";

    /// <summary>The namespace of the data of answers.</summary>
    public const string Responses = "ObsWebSocket.Core.Protocol.Responses";

    /// <summary>The namespace of the data of events.</summary>
    public const string Events = "ObsWebSocket.Core.Protocol.Events";

    /// <summary>Gets a value indicating whether the library sends it, rather than OBS.</summary>
    public bool IsSent => Namespace is Requests;

    /// <summary>Finds a property by its name in the protocol.</summary>
    /// <param name="key">The name.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    public MessageField? Find(string key) => Fields.FirstOrDefault(field => field.Key == key);
}
