using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>Reads and writes a setting that takes one of a few known numbers, and keeps one it does not know.</summary>
/// <typeparam name="T">The setting, an enumeration of <see langword="int"/>.</typeparam>
public sealed class ObsNumberValueConverter<T> : JsonConverter<T>
    where T : struct, Enum
{
    /// <inheritdoc/>
    public override T Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => Unsafe.BitCast<int, T>(ObsNumbers.ReadInt32(ref reader));

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteNumberValue(Unsafe.BitCast<T, int>(value));
    }
}
