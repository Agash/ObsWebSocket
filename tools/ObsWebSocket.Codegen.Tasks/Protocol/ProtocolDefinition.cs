using System.Text.Json;

namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>The content of <c>protocol.json</c>.</summary>
/// <param name="Enums">The enums.</param>
/// <param name="Requests">The requests.</param>
/// <param name="Events">The events.</param>
internal sealed record ProtocolDefinition(
    IReadOnlyList<EnumDefinition> Enums,
    IReadOnlyList<RequestDefinition> Requests,
    IReadOnlyList<EventDefinition> Events
)
{
    /// <summary>Reads the definition.</summary>
    /// <param name="json">The content of <c>protocol.json</c>.</param>
    /// <returns>The definition.</returns>
    /// <exception cref="JsonException">The definition has another shape, such as a key that is not known here.</exception>
    public static ProtocolDefinition Parse(ReadOnlySpan<byte> json) =>
        JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.ProtocolDefinition)
        ?? throw new JsonException("The protocol definition is empty.");
}
