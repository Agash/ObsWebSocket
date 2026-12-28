using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core;

/// <summary>The data of a response or an event as OBS sent it, read into a type on demand.</summary>
/// <remarks>
/// It holds the bytes of the format the connection uses. Reading goes from them straight into the type, so a payload
/// nobody reads costs nothing.
/// </remarks>
public sealed class ObsPayload
{
    private const int DescriptionLimit = 512;

    private readonly ObsWireFormat? _format;
    private readonly ReadOnlyMemory<byte> _raw;

    internal ObsPayload(ObsWireFormat format, ReadOnlyMemory<byte> raw)
    {
        _format = format;
        _raw = raw;
        IsEmpty = raw.IsEmpty || format.IsNull(raw);
    }

    private ObsPayload() => IsEmpty = true;

    /// <summary>Gets a payload without data.</summary>
    public static ObsPayload Empty { get; } = new();

    /// <summary>Gets a value indicating whether OBS sent no data.</summary>
    [MemberNotNullWhen(false, nameof(_format))]
    public bool IsEmpty { get; }

    /// <summary>Reads the data as a type of the protocol.</summary>
    /// <typeparam name="T">A response or event data type of this library.</typeparam>
    /// <returns>The value, or <see langword="null"/> when OBS sent no data.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The data does not have this shape.</exception>
    public T? Read<T>()
        where T : class => IsEmpty ? null : Guard(() => _format.Read<T>(_raw), typeof(T));

    /// <summary>Reads the data as a type of your own.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="typeInfo">Its metadata, usually from your own <c>JsonSerializerContext</c>.</param>
    /// <returns>The value, or the default of <typeparamref name="T"/> when OBS sent no data.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The data does not have this shape.</exception>
    public T? Read<T>(JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        return IsEmpty ? default : Guard(() => _format.Read(_raw, typeInfo), typeof(T));
    }

    /// <summary>Gets the data as JSON, whichever format the connection uses.</summary>
    /// <returns>The JSON, or <see langword="null"/> when OBS sent no data.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The data is damaged.</exception>
    public JsonElement? ToJson() =>
        IsEmpty ? null : Guard<JsonElement?>(() => _format.ToJson(_raw), typeof(JsonElement));

    /// <summary>Returns the start of the data as JSON.</summary>
    /// <returns>JSON of at most 512 characters.</returns>
    public override string ToString()
    {
        if (IsEmpty)
        {
            return "(no data)";
        }

        try
        {
            string json = _format.ToJson(_raw).GetRawText();
            return json.Length > DescriptionLimit ? $"{json.AsSpan(0, DescriptionLimit)}..." : json;
        }
        catch (Exception exception) when (ObsWireFormat.IsUnreadable(exception))
        {
            // Deliberately not logged: this is the text a log entry about the damaged payload shows.
            return $"({_raw.Length} unreadable bytes)";
        }
    }

    /// <summary>Whether the data has one of these fields, no fields at all, or is no object.</summary>
    internal bool CouldHave(string[] fields) =>
        IsEmpty || Guard(() => _format.HasAnyField(_raw, fields), typeof(object));

    private T Guard<T>(Func<T> read, Type type)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (ObsWireFormat.IsUnreadable(exception))
        {
            throw new ObsWebSocketSerializationException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Could not read {_raw.Length} bytes of {_format?.SubProtocol} as {type.Name}: {exception.Message}"
                ),
                exception
            );
        }
    }
}
