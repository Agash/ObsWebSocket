using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

internal sealed record MyAnswer([property: JsonPropertyName("someValue")] int SomeValue);
