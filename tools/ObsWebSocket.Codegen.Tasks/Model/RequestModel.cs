using ObsWebSocket.Codegen.Tasks.Emitters;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>A request.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Documentation">What it does.</param>
/// <param name="Obsolete">Why it should not be used, if so.</param>
/// <param name="Data">What it takes, if anything.</param>
/// <param name="Answer">What OBS answers, if anything.</param>
/// <param name="Entities">What it is about, the subject first.</param>
internal sealed record RequestModel(
    string Name,
    Documentation Documentation,
    string? Obsolete,
    Message? Data,
    Message? Answer,
    IReadOnlyList<EntityReference> Entities
)
{
    /// <summary>Gets a value indicating whether OBS refuses the request outside a batch.</summary>
    public bool IsOnlyInBatches => Name is "Sleep";
}
