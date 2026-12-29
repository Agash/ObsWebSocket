using System.Text;
using System.Text.Json;
using MessagePack;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>Payloads as OBS would send them, written down as JSON.</summary>
internal static class Wire
{
    /// <summary>Gets a value that has to be there.</summary>
    /// <param name="value">What may be missing.</param>
    /// <returns>The value.</returns>
    public static JsonElement Required(JsonElement? value) =>
        value ?? throw new AssertFailedException("The value is missing.");

    public static ObsPayload Payload(SerializationFormat format, string json) =>
        new(
            ObsWireFormat.Of(format),
            format == SerializationFormat.Json
                ? Encoding.UTF8.GetBytes(json)
                : MessagePackSerializer.ConvertFromJson(json)
        );
}
