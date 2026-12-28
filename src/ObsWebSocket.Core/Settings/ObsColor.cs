using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>A color of a setting.</summary>
/// <remarks>
/// OBS stores a color as one number with red in the lowest byte, then green, blue and alpha. Where a kind has an
/// opacity of its own, OBS ignores the alpha.
/// </remarks>
/// <param name="Red">The red part.</param>
/// <param name="Green">The green part.</param>
/// <param name="Blue">The blue part.</param>
/// <param name="Alpha">The opacity, from 0 to 255.</param>
[JsonConverter(typeof(ObsColorConverter))]
[StructLayout(LayoutKind.Auto)]
public readonly record struct ObsColor(byte Red, byte Green, byte Blue, byte Alpha = 255)
{
    /// <summary>Gets the number OBS stores.</summary>
    public uint Value => (uint)(Red | (Green << 8) | (Blue << 16) | (Alpha << 24));

    /// <summary>Makes a color from the number OBS stores.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The color.</returns>
    public static ObsColor FromValue(uint value) =>
        new((byte)value, (byte)(value >> 8), (byte)(value >> 16), (byte)(value >> 24));

    /// <summary>Takes over a color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The same color for a setting.</returns>
    public static ObsColor FromColor(Color color) => new(color.R, color.G, color.B, color.A);

    /// <summary>Gives the color to other code.</summary>
    /// <returns>The same color.</returns>
    public Color ToColor() => Color.FromArgb(Alpha, Red, Green, Blue);

    /// <summary>Writes the color as a style sheet does.</summary>
    /// <returns>The color, such as <c>#FF8000</c>, with the alpha at the end when it is not opaque.</returns>
    public override string ToString() =>
        Alpha is byte.MaxValue
            ? $"#{Red:X2}{Green:X2}{Blue:X2}"
            : $"#{Red:X2}{Green:X2}{Blue:X2}{Alpha:X2}";
}
