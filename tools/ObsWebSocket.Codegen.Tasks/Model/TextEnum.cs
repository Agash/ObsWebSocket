namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>An enum whose values the protocol writes as text.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Members">Its members. The first stands for a value that is not known.</param>
internal sealed record TextEnum(string Name, IReadOnlyList<TextEnumMember> Members);
