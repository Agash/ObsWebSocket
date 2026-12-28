using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>Effects on the font of a text source.</summary>
[Flags]
[JsonConverter(typeof(ObsNumberValueConverter<ObsFontEffects>))]
public enum ObsFontEffects
{
    /// <summary>No effect.</summary>
    None = 0,

    /// <summary>Bold.</summary>
    Bold = 1,

    /// <summary>Italic.</summary>
    Italic = 2,

    /// <summary>Underlined.</summary>
    Underline = 4,

    /// <summary>Struck through.</summary>
    Strikeout = 8,
}
