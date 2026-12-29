namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>A member of a <see cref="TextEnum"/>.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Text">What the protocol writes.</param>
/// <param name="Description">What it means, if the protocol says so.</param>
internal sealed record TextEnumMember(string Name, string Text, string? Description);
