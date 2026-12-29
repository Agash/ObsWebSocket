using System.Reflection;
using ObsWebSocket.Core;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Runs a test over JSON and over MessagePack.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class BothFormatsAttribute : Attribute, ITestDataSource
{
    /// <inheritdoc/>
    public IEnumerable<object?[]> GetData(MethodInfo methodInfo) =>
        Enum.GetValues<SerializationFormat>().Select(format => (object?[])[format]);

    /// <inheritdoc/>
    public string? GetDisplayName(MethodInfo methodInfo, object?[]? data) =>
        $"{methodInfo.Name} ({data?[0]})";
}
