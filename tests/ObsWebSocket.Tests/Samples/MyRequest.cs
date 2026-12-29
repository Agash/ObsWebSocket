using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

/// <summary>A request payload the library does not model, described by the consumer's context.</summary>
/// <param name="SomeField">An arbitrary field.</param>
internal sealed record MyRequest([property: JsonPropertyName("someField")] int SomeField);
