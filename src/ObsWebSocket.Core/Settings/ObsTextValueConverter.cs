using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>Reads and writes a setting that takes one of a few known texts, and keeps one it does not know.</summary>
/// <typeparam name="T">The setting.</typeparam>
public sealed class ObsTextValueConverter<T> : JsonConverter<T>
    where T : struct, IObsTextValue<T>
{
    /// <inheritdoc/>
    public override T Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        reader.TokenType is JsonTokenType.String && reader.GetString() is { } text
            ? T.FromValue(text)
            : throw new JsonException($"{typeof(T).Name} is a text.");

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.Value);
    }
}
