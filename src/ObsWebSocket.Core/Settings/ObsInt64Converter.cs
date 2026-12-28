using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>Reads a whole number of a setting, which OBS may hold with a fraction.</summary>
internal sealed class ObsInt64Converter : JsonConverter<long>
{
    /// <inheritdoc/>
    public override long Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => ObsNumbers.ReadInt64(ref reader);

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}
