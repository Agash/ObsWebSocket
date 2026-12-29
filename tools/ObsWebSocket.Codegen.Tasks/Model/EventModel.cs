using ObsWebSocket.Codegen.Tasks.Emitters;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>An event.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Documentation">What it tells.</param>
/// <param name="Obsolete">Why it should not be used, if so.</param>
/// <param name="Data">What it carries, if anything.</param>
internal sealed record EventModel(
    string Name,
    Documentation Documentation,
    string? Obsolete,
    Message? Data
);
