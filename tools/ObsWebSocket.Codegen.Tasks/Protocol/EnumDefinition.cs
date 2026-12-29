namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>An enum of the protocol.</summary>
/// <param name="EnumType">Its name.</param>
/// <param name="EnumIdentifiers">Its members.</param>
internal sealed record EnumDefinition(
    string EnumType,
    IReadOnlyList<EnumMemberDefinition> EnumIdentifiers
);
