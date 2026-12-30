using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using MessagePack;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A filter of a source, as the lists of filters carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsFilter : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("filterName")]
    [Key("filterName")]
    public required string FilterName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the kind.</summary>
    [JsonPropertyName("filterKind")]
    [Key("filterKind")]
    public required string FilterKind
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the position among the filters of the source.</summary>
    [JsonPropertyName("filterIndex")]
    [Key("filterIndex")]
    public required int FilterIndex { get; init; }

    /// <summary>Gets or initializes a value indicating whether the filter is enabled.</summary>
    [JsonPropertyName("filterEnabled")]
    [Key("filterEnabled")]
    public required bool FilterEnabled { get; init; }

    /// <summary>Gets or initializes the settings.</summary>
    [JsonPropertyName("filterSettings")]
    [Key("filterSettings")]
    [SuppressMessage(
        "Naming",
        "CA1721",
        Justification = "The field of the protocol, which GetFilterSettings reads as a type."
    )]
    public JsonElement? FilterSettings { get; init; }

    /// <summary>Reads <see cref="FilterSettings"/> as a type of your own.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="typeInfo">Its metadata, usually from your own <c>JsonSerializerContext</c>.</param>
    /// <returns>The settings, or the default of <typeparamref name="T"/> when OBS sent none.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The settings have another shape.</exception>
    public T? GetFilterSettings<T>(JsonTypeInfo<T> typeInfo) =>
        ObsFreeForm.Read(FilterSettings, typeInfo, "filterSettings", nameof(ObsFilter));

    /// <summary>Reads <see cref="FilterSettings"/> as a settings type.</summary>
    /// <typeparam name="T">The type, of the library or your own.</typeparam>
    /// <returns>The settings, or <see langword="null"/> when OBS sent none.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The settings have another shape.</exception>
    public T? GetFilterSettings<T>()
        where T : class, IObsSettings<T> =>
        ObsFreeForm.Read(FilterSettings, T.TypeInfo, "filterSettings", nameof(ObsFilter));
}
