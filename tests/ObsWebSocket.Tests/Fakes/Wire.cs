using System.Text;
using MessagePack;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>Payloads as OBS would send them, written down as JSON.</summary>
internal static class Wire
{
    public static ObsPayload Payload(SerializationFormat format, string json) =>
        new(
            ObsWireFormat.Of(format),
            format == SerializationFormat.Json
                ? Encoding.UTF8.GetBytes(json)
                : MessagePackSerializer.ConvertFromJson(json)
        );
}
