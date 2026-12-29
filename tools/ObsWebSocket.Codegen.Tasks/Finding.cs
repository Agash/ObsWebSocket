namespace ObsWebSocket.Codegen.Tasks;

/// <summary>Something generation cannot decide by itself.</summary>
/// <param name="Code">Its code.</param>
/// <param name="IsError">Whether it stops generation.</param>
/// <param name="Message">What it is.</param>
internal sealed record Finding(string Code, bool IsError, string Message);
