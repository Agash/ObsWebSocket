using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>An entry of a list of files, as a slideshow or a playlist has it.</summary>
/// <param name="Path">The file, folder or address.</param>
/// <param name="Uuid">The identifier OBS gives the entry.</param>
/// <param name="Selected">Whether the entry is selected in the settings window of OBS.</param>
/// <param name="Hidden">Whether the entry is hidden there.</param>
public sealed record ObsListFile(
    [property: JsonPropertyName("value")] string Path,
    [property: JsonPropertyName("uuid")] string? Uuid = null,
    [property: JsonPropertyName("selected")] bool? Selected = null,
    [property: JsonPropertyName("hidden")] bool? Hidden = null
)
{
    /// <summary>Takes a path as an entry.</summary>
    /// <param name="path">The file, folder or address.</param>
    public static implicit operator ObsListFile(string path) => FromString(path);

    /// <summary>Takes a path as an entry.</summary>
    /// <param name="path">The file, folder or address.</param>
    /// <returns>The entry.</returns>
    public static ObsListFile FromString(string path) => new(path);
}
