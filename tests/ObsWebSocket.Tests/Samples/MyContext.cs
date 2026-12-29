using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

[JsonSourceGenerationOptions(
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(OverlaySettings))]
[JsonSerializable(typeof(MyRequest))]
[JsonSerializable(typeof(MyAnswer))]
internal sealed partial class MyContext : JsonSerializerContext;
