using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>An enum whose values the protocol writes as numbers.</summary>
/// <param name="Name">Its name.</param>
/// <param name="UnderlyingType">The type of the numbers.</param>
/// <param name="IsFlags">Whether the values combine.</param>
/// <param name="Members">Its members.</param>
internal sealed record NumberEnum(
    string Name,
    string UnderlyingType,
    bool IsFlags,
    IReadOnlyList<EnumMemberDefinition> Members
)
{
    /// <summary>Reads the enum from its definition.</summary>
    /// <param name="definition">The definition.</param>
    /// <returns>The enum.</returns>
    public static NumberEnum From(EnumDefinition definition) =>
        new(
            // The answer to a request already has a RequestStatus, which carries this code.
            definition.EnumType
                is "RequestStatus"
                ? "RequestStatusCode"
                : definition.EnumType,
            definition.EnumIdentifiers.All(member => byte.TryParse(member.ValueText, out _))
                ? "byte"
                : "int",
            definition.EnumIdentifiers.Any(member =>
                member.ValueText.Contains("<<", StringComparison.Ordinal)
            ),
            definition.EnumIdentifiers
        );
}
