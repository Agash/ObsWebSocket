using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

/// <summary>Settings whose only property cannot be serialized.</summary>
/// <param name="Value">The property that refuses.</param>
internal sealed record BrokenSettings(
    [property: JsonConverter(typeof(RefusingConverter))] Unwritable Value
);
