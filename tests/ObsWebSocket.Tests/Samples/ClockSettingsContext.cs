using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

[JsonSourceGenerationOptions(
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(ClockSettings))]
internal sealed partial class ClockSettingsContext : JsonSerializerContext;
