using System.Text.Json;
using Microsoft.Build.Framework;
using ObsWebSocket.Codegen.Tasks.Protocol;
using ObsWebSocket.Codegen.Tasks.Settings;

namespace ObsWebSocket.Codegen.Tasks;

/// <summary>Writes the C# sources of the protocol definition into the library.</summary>
public sealed class GenerateObsWebSocketSourcesTask
    : Microsoft.Build.Utilities.Task,
        ICancelableTask,
        IDisposable
{
    private readonly CancellationTokenSource _canceled = new();

    /// <summary>Gets or sets the checked-in protocol definition.</summary>
    [Required]
    public string ProtocolPath { get; set; } = string.Empty;

    /// <summary>Gets or sets the checked-in settings of OBS's own sources and filters.</summary>
    [Required]
    public string SettingsPath { get; set; } = string.Empty;

    /// <summary>Gets or sets the directory the sources are written to.</summary>
    [Required]
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the commit of obs-websocket to fetch the protocol definition from first.</summary>
    /// <remarks>Empty in a build, which never uses the network. Only the target <c>RefreshObsProtocol</c> sets it.</remarks>
    public string RefreshCommit { get; set; } = string.Empty;

    /// <inheritdoc/>
    public override bool Execute()
    {
        try
        {
            ProtocolFile file = new(ProtocolPath);
            if (RefreshCommit is not "")
            {
                string hash = file.Refresh(RefreshCommit, _canceled.Token);
                Log.LogMessage(
                    MessageImportance.High,
                    $"The protocol definition is the one of {RefreshCommit} ({hash})."
                );
            }

            Findings findings = new();
            IReadOnlyDictionary<string, string> sources = CodeGenerator.Generate(
                ProtocolDefinition.Parse(file.Read()),
                SettingsSchema.Parse(File.ReadAllText(SettingsPath)),
                findings
            );
            Report(findings);
            if (findings.HasErrors)
            {
                return false;
            }

            SourceDirectory.Write(OutputDirectory, sources);
            Log.LogMessage(
                MessageImportance.High,
                $"Generated {sources.Count} source files in '{OutputDirectory}'."
            );
            return true;
        }
        catch (Exception exception)
            when (exception
                    is IOException
                        or JsonException
                        or HttpRequestException
                        or InvalidDataException
                        or OperationCanceledException
            )
        {
            Log.LogErrorFromException(exception, showStackTrace: false);
            return false;
        }
    }

    /// <inheritdoc/>
    public void Cancel() => _canceled.Cancel();

    /// <inheritdoc/>
    public void Dispose() => _canceled.Dispose();

    private void Report(Findings findings)
    {
        foreach (Finding finding in findings.All)
        {
            if (finding.IsError)
            {
                Log.LogError(
                    subcategory: null,
                    finding.Code,
                    helpKeyword: null,
                    ProtocolPath,
                    lineNumber: 0,
                    columnNumber: 0,
                    endLineNumber: 0,
                    endColumnNumber: 0,
                    finding.Message
                );
            }
            else
            {
                Log.LogWarning(
                    subcategory: null,
                    finding.Code,
                    helpKeyword: null,
                    ProtocolPath,
                    lineNumber: 0,
                    columnNumber: 0,
                    endLineNumber: 0,
                    endColumnNumber: 0,
                    finding.Message
                );
            }
        }
    }
}
