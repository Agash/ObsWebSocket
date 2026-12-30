using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text.Json;

namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>The checked-in protocol definition and, next to it, the commit of obs-websocket it is from.</summary>
/// <remarks>The generated types are the public API of the library, so a definition that is not from that commit is refused.</remarks>
/// <param name="path">The path of <c>protocol.json</c>.</param>
[SuppressMessage("Design", "MA0045", Justification = "MSBuild calls a task synchronously.")]
internal sealed class ProtocolFile(string path)
{
    private readonly string _lockPath = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(path)) ?? string.Empty,
        "protocol.lock.json"
    );

    /// <summary>Reads the definition.</summary>
    /// <returns>Its content.</returns>
    /// <exception cref="InvalidDataException">It is not the one of the commit.</exception>
    public byte[] Read()
    {
        ProtocolLock origin = ReadLock();
        byte[] content = File.ReadAllBytes(path);
        string hash = Hash(content);
        return hash == origin.Sha256
            ? content
            : throw new InvalidDataException(
                $"'{path}' is not the definition of the commit {origin.Commit} in protocol.lock.json: its hash is {hash}, "
                    + $"not {origin.Sha256}. Restore it from git, or fetch another one with the target RefreshObsProtocol."
            );
    }

    /// <summary>Fetches the definition of a commit. Nothing else here uses the network.</summary>
    /// <param name="commit">The commit.</param>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>The hash of the definition.</returns>
    public string Refresh(string commit, CancellationToken cancellationToken)
    {
        ProtocolLock origin = ReadLock() with { Commit = commit };
        using HttpClient http = new();
        using HttpRequestMessage request = new(HttpMethod.Get, origin.Address);
        using HttpResponseMessage response = http.Send(request, cancellationToken);
        _ = response.EnsureSuccessStatusCode();
        using MemoryStream content = new();
        response.Content.CopyTo(content, context: null, cancellationToken);

        byte[] definition = content.ToArray();
        string hash = Hash(definition);
        File.WriteAllBytes(path, definition);
        File.WriteAllText(
            _lockPath,
            JsonSerializer
                .Serialize(
                    origin with
                    {
                        Sha256 = hash,
                    },
                    ProtocolLockJsonContext.Instance.ProtocolLock
                )
                .ReplaceLineEndings("\n") + "\n"
        );
        return hash;
    }

    private static string Hash(byte[] content) =>
        Convert.ToHexStringLower(SHA256.HashData(content));

    private ProtocolLock ReadLock() =>
        JsonSerializer.Deserialize(
            File.ReadAllBytes(_lockPath),
            ProtocolLockJsonContext.Instance.ProtocolLock
        ) ?? throw new JsonException($"'{_lockPath}' is empty.");
}
