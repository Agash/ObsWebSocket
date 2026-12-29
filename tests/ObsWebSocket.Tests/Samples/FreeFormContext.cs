using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

[JsonSourceGenerationOptions(
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(OverlayCue))]
internal sealed partial class FreeFormContext : JsonSerializerContext;
