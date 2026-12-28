using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization.Metadata;

namespace ObsWebSocket.Core.Settings;

/// <summary>The settings of one kind of input, filter, transition, output or stream service.</summary>
/// <remarks>
/// Implement one of the interfaces that extend this one on a type of your own, and it is taken wherever a settings
/// type of the library is. That is the way to set up the sources and filters of a plug-in.
/// </remarks>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
[SuppressMessage(
    "Design",
    "CA1000:Do not declare static members on generic types",
    Justification = "The members belong to the type that implements the interface."
)]
public interface IObsSettings<TSelf>
    where TSelf : class, IObsSettings<TSelf>
{
    /// <summary>Gets the kind that takes these settings, as OBS names it.</summary>
    static abstract string Kind { get; }

    /// <summary>Gets what reads and writes the settings, from a <c>JsonSerializerContext</c>.</summary>
    static abstract JsonTypeInfo<TSelf> TypeInfo { get; }
}
