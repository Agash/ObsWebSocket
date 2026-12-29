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

    /// <summary>Reads the value of such a field.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="typeInfo">What reads it.</param>
    /// <param name="field">The field, for the message of an exception.</param>
    /// <param name="owner">The type with the field, for the message of an exception.</param>
    /// <returns>The value, or the default of <typeparamref name="T"/> when there is none.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The value has another shape.</exception>
    public static T? Read<T>(
        JsonElement? value,
        JsonTypeInfo<T> typeInfo,
        string field,
        string owner
    )
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        if (value is not { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } json)
        {
            return default;
        }

        try
        {
            return json.Deserialize(typeInfo);
        }
        catch (Exception exception)
            when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            throw new ObsWebSocketSerializationException(
                $"Could not read '{field}' of {owner} as {typeof(T).Name}.",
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
