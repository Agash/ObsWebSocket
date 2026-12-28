using System.Text.Json;

namespace ObsWebSocket.Core.Settings;

/// <summary>Reads whole numbers the way OBS does.</summary>
/// <remarks>
/// OBS stores a number as whoever set it wrote it and converts it when it reads it, so a whole number can arrive with a
/// fraction, as <c>30.0</c> or even <c>30.5</c>.
/// </remarks>
internal static class ObsNumbers
{
    /// <summary>Reads a whole number.</summary>
    /// <param name="reader">The reader, at the number.</param>
    /// <returns>The number, without its fraction.</returns>
    /// <exception cref="JsonException">There is no number of that size.</exception>
    public static long ReadInt64(ref Utf8JsonReader reader)
    {
        if (reader.TokenType is not JsonTokenType.Number)
        {
            throw new JsonException($"Expected a number, not {reader.TokenType}.");
        }

        if (reader.TryGetInt64(out long whole))
        {
            return whole;
        }

        double number = reader.GetDouble();
        return number is >= long.MinValue and < long.MaxValue
            ? (long)number
            : throw new JsonException("The number is too large.");
    }

    /// <inheritdoc cref="ReadInt64"/>
    public static int ReadInt32(ref Utf8JsonReader reader) =>
        ReadInt64(ref reader) is >= int.MinValue and <= int.MaxValue and var number
            ? (int)number
            : throw new JsonException("The number is too large.");
}
