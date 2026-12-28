namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>The types a setting has that are not a list of known values.</summary>
internal static class SettingsPropertyTypes
{
    /// <summary>On or off.</summary>
    public const string Flag = "flag";

    /// <summary>A whole number.</summary>
    public const string Integer = "int";

    /// <summary>A whole number of 64 bits.</summary>
    public const string Long = "long";

    /// <summary>A number.</summary>
    public const string Double = "double";

    /// <summary>A text.</summary>
    public const string Text = "text";

    /// <summary>A color.</summary>
    public const string Color = "color";

    /// <summary>A font.</summary>
    public const string Font = "font";

    /// <summary>A frame rate.</summary>
    public const string FrameRate = "framerate";

    /// <summary>A list of files.</summary>
    public const string Files = "files";
}
