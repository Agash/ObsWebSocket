using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

/// <summary>Refuses to read or write, as a faulty caller converter would.</summary>
internal sealed class RefusingConverter : JsonConverter<Unwritable>
{
    public override Unwritable Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => throw new JsonException("cannot read");

    public override void Write(
        Utf8JsonWriter writer,
        Unwritable value,
        JsonSerializerOptions options
    ) => throw new JsonException("cannot write");
}
