using System.Text.Json.Serialization;

namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>The content of <c>protocol.lock.json</c>: where <c>protocol.json</c> is from.</summary>
/// <param name="Comment">What the file is for.</param>
/// <param name="Repository">The address of the repository.</param>
/// <param name="Path">The path of the definition in it.</param>
/// <param name="Commit">The commit.</param>
/// <param name="Sha256">The hash of the definition.</param>
internal sealed record ProtocolLock(
    [property: JsonPropertyName("$comment")] IReadOnlyList<string> Comment,
    Uri Repository,
    string Path,
    string Commit,
    string Sha256
)
{
    /// <summary>Gets the address of the definition at the commit, which cannot change.</summary>
    [JsonIgnore]
    public Uri Address =>
        new($"https://raw.githubusercontent.com{Repository.AbsolutePath}/{Commit}/{Path}");
}
