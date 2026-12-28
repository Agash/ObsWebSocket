using Microsoft.Build.Framework;

namespace ObsWebSocket.Codegen.Tasks;

/// <summary>Writes the C# sources of the protocol definition into the library.</summary>
public sealed class GenerateObsWebSocketSourcesTask : Microsoft.Build.Utilities.Task
{
    /// <summary>Gets or sets the checked-in protocol definition.</summary>
    [Required]
    public string ProtocolPath { get; set; } = string.Empty;

    /// <summary>Gets or sets the checked-in settings of OBS's own sources and filters.</summary>
    [Required]
    public string SettingsPath { get; set; } = string.Empty;

    /// <summary>Gets or sets the directory the sources are written to.</summary>
    [Required]
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an upstream commit to refresh the checked-in protocol definition to before generating.
    /// </summary>
    /// <remarks>
    /// Empty for every ordinary build, which then generates purely from repository content. Set
    /// only by an explicit refresh, so the network is never a silent build input.
    /// </remarks>
    public string RefreshCommit { get; set; } = string.Empty;

    /// <inheritdoc/>
    public override bool Execute()
    {
        int exitCode = ProtocolCodegenRunner
            .GenerateAsync(
                protocolPath: ProtocolPath,
                settingsPath: SettingsPath,
                outputDirectory: OutputDirectory,
                refreshCommit: RefreshCommit,
                cancellationToken: CancellationToken.None,
                logInfo: message => Log.LogMessage(MessageImportance.High, message),
                logWarning: message => Log.LogWarning(message),
                logError: message => Log.LogError(message)
            )
            .GetAwaiter()
            .GetResult();

        return exitCode == 0 && !Log.HasLoggedErrors;
    }
}
