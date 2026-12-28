namespace ObsWebSocket.Codegen.Tasks.Generation.Settings;

/// <summary>A kind OBS registers that has no settings type.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Reason">Why it has none.</param>
internal sealed record UnmodeledKind(string Kind, string Reason);
