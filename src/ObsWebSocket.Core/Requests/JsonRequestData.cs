using System.Text.Json;
using MessagePack;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Requests;

/// <summary>Request data given as JSON.</summary>
internal sealed class JsonRequestData(JsonElement value) : ObsRequestData
{
    public override void Write(Utf8JsonWriter writer) => value.WriteTo(writer);

    public override void Write(ref MessagePackWriter writer) =>
        writer.Serialize(value, MessagePackWireFormat.Options);
}
