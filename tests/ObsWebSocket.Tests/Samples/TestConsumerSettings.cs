using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

internal sealed record TestConsumerSettings(
    [property: JsonPropertyName("custom_key")] string? CustomKey = null,
    [property: JsonPropertyName("custom_count")] int? CustomCount = null
);
