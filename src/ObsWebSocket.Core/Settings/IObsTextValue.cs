using System.Diagnostics.CodeAnalysis;

namespace ObsWebSocket.Core.Settings;

/// <summary>A setting that takes one of a few known texts.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
[SuppressMessage(
    "Design",
    "CA1000:Do not declare static members on generic types",
    Justification = "The member belongs to the type that implements the interface."
)]
public interface IObsTextValue<TSelf>
    where TSelf : struct, IObsTextValue<TSelf>
{
    /// <summary>Gets the text OBS stores.</summary>
    string Value { get; }

    /// <summary>Makes a value from the text OBS stores.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The value.</returns>
    static abstract TSelf FromValue(string value);
}
