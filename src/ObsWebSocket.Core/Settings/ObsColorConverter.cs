using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>Reads and writes a color as the number OBS stores.</summary>
internal sealed class ObsColorConverter : JsonConverter<ObsColor>
{
    /// <inheritdoc/>
    public override ObsColor Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        // OBS holds 64 bits and uses the lower 32, which some programs fill with a negative number.
        ObsColor.FromValue(unchecked((uint)ObsNumbers.ReadInt64(ref reader)));

    /// <inheritdoc/>
    public override void Write(
        Utf8JsonWriter writer,
        ObsColor value,
        JsonSerializerOptions options
    ) => writer.WriteNumberValue(value.Value);
}
