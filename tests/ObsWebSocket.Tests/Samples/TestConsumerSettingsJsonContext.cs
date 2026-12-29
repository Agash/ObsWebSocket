using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

[JsonSerializable(typeof(TestConsumerSettings))]
[JsonSourceGenerationOptions(
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
)]
internal sealed partial class TestConsumerSettingsJsonContext : JsonSerializerContext;
