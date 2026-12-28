using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MessagePack;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Requests;

/// <summary>Request data of a caller's type. It only has a JSON contract, so MessagePack writes its JSON.</summary>
internal sealed class CustomRequestData<T>(T value, JsonTypeInfo<T> typeInfo) : ObsRequestData
{
    public override void Write(Utf8JsonWriter writer) =>
        JsonSerializer.Serialize(writer, value, typeInfo);

    public override void Write(ref MessagePackWriter writer) =>
        writer.Serialize(
            JsonSerializer.SerializeToElement(value, typeInfo),
            MessagePackWireFormat.Options
        );
}
