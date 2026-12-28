using System.Text.Json;
using MessagePack;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Requests;

/// <summary>Request data of a generated type, which both formats write directly.</summary>
internal sealed class ProtocolRequestData<T>(T value) : ObsRequestData
    where T : class
{
    public override void Write(Utf8JsonWriter writer) =>
        JsonSerializer.Serialize(writer, value, JsonWireFormat.TypeInfoOf<T>());

    public override void Write(ref MessagePackWriter writer) =>
        writer.Serialize(value, MessagePackWireFormat.Options);
}
