using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

[JsonSourceGenerationOptions(
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(BrokenSettings))]
internal sealed partial class BrokenSettingsContext : JsonSerializerContext;
