using System.Globalization;

namespace ObsWebSocket.Core;

/// <summary>Durations in messages to people.</summary>
internal static class TimeSpanText
{
    /// <summary>Writes a duration as seconds with at most one decimal place, such as <c>2.5 s</c>.</summary>
    public static string InSeconds(this TimeSpan duration) =>
        string.Create(CultureInfo.InvariantCulture, $"{duration.TotalSeconds:0.#} s");
}
