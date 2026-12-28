namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>Keys a plug-in uses that are nobody's to set.</summary>
/// <param name="Source">The file, below <c>plugins</c>.</param>
/// <param name="Keys">The keys.</param>
/// <param name="Reason">Why they are left out.</param>
internal sealed record IgnoredSettings(string Source, IReadOnlyList<string> Keys, string Reason);
