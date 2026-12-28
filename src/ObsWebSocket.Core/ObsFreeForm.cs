using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace ObsWebSocket.Core;

/// <summary>Writes and checks the fields whose shape the protocol leaves open, such as the settings of an input.</summary>
internal static class ObsFreeForm
{
    /// <summary>Writes a value for such a field.</summary>
    /// <typeparam name="T">Its type.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="typeInfo">What writes it.</param>
    /// <param name="field">The field, for the message of an exception.</param>
    /// <returns>The value as JSON.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The value cannot be written.</exception>
    public static JsonElement Write<T>(T value, JsonTypeInfo<T> typeInfo, string field)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        try
        {
            return JsonSerializer.SerializeToElement(value, typeInfo);
        }
        catch (Exception exception)
            when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw new ObsWebSocketSerializationException(
                $"Could not serialize {typeof(T).Name} for '{field}'.",
                exception
            );
        }
    }

    /// <summary>Insists on a value OBS always sends.</summary>
    /// <typeparam name="T">Its type.</typeparam>
    /// <param name="value">What was read.</param>
    /// <param name="field">The field, for the message of an exception.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ObsWebSocketSerializationException">OBS sent none.</exception>
    public static T Required<T>(T? value, string field)
        where T : class =>
        value ?? throw new ObsWebSocketSerializationException($"OBS sent no '{field}'.");
}
