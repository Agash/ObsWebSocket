using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using ObsWebSocket.Core;

namespace ObsWebSocket.Tests.Analyzers;

/// <summary>The body of an async method that gets a client, compiled and given to an analyzer.</summary>
internal static class AnalyzedCode
{
    private static readonly ImmutableArray<MetadataReference> _references = References();

    /// <summary>Finds what an analyzer reports.</summary>
    /// <returns>The texts of the reported places, each with its rule.</returns>
    public static async Task<string[]> ReportsAsync(
        DiagnosticAnalyzer analyzer,
        string body,
        CancellationToken cancellationToken
    )
    {
        using AdhocWorkspace workspace = new();
        Document document = DocumentWith(workspace, body);
        SourceText text = await document.GetTextAsync(cancellationToken);
        return
        [
            .. (await DiagnosticsAsync(document, analyzer, cancellationToken)).Select(found =>
                $"{found.Id} {text.ToString(found.Location.SourceSpan)}"
            ),
        ];
    }

    /// <summary>Applies the fix of the first report.</summary>
    /// <returns>The body afterwards.</returns>
    public static async Task<string> FixAsync(
        DiagnosticAnalyzer analyzer,
        CodeFixProvider provider,
        string body,
        CancellationToken cancellationToken
    )
    {
        using AdhocWorkspace workspace = new();
        Document document = DocumentWith(workspace, body);
        Diagnostic found = (await DiagnosticsAsync(document, analyzer, cancellationToken))[0];
        List<CodeAction> fixes = [];
        await provider.RegisterCodeFixesAsync(
            new CodeFixContext(document, found, (fix, _) => fixes.Add(fix), cancellationToken)
        );
        ImmutableArray<CodeActionOperation> operations = await fixes
            .Single()
            .GetOperationsAsync(cancellationToken);
        Document? changed = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution.GetDocument(document.Id);
        Assert.IsNotNull(changed);
        string code = (await changed.GetTextAsync(cancellationToken)).ToString();
        return code[
            (code.IndexOf("/*body*/", StringComparison.Ordinal) + 8)..code.IndexOf(
                "/*end*/",
                StringComparison.Ordinal
            )
        ];
    }

    private static async Task<ImmutableArray<Diagnostic>> DiagnosticsAsync(
        Document document,
        DiagnosticAnalyzer analyzer,
        CancellationToken cancellationToken
    )
    {
        Compilation? compilation = await document.Project.GetCompilationAsync(cancellationToken);
        Assert.IsNotNull(compilation);
        Assert.IsEmpty(
            compilation
                .GetDiagnostics(cancellationToken)
                .Where(found => found.Severity is DiagnosticSeverity.Error)
        );
        ImmutableArray<Diagnostic> all = await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync(cancellationToken);
        return [.. all.OrderBy(found => found.Location.SourceSpan.Start)];
    }

    private static Document DocumentWith(AdhocWorkspace workspace, string body) =>
        workspace
            .AddProject(
                ProjectInfo.Create(
                    ProjectId.CreateNewId(),
                    VersionStamp.Default,
                    "Code",
                    "Code",
                    LanguageNames.CSharp,
                    compilationOptions: new CSharpCompilationOptions(
                        OutputKind.DynamicallyLinkedLibrary
                    ),
                    metadataReferences: _references
                )
            )
            .AddDocument(
                "Code.cs",
                $$"""
                using System.Threading.Tasks;
                using ObsWebSocket.Core;
                using ObsWebSocket.Core.Protocol;
                using ObsWebSocket.Core.Protocol.Requests;

                public static class Code
                {
                    public static async Task RunAsync(ObsWebSocketClient client, RequestBatchExecutionType any)
                    {
                        await Task.Yield();
                        /*body*/{{body}}/*end*/
                    }
                }
                """
            );

    private static ImmutableArray<MetadataReference> References() =>
        [
            .. ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Where(path =>
                    Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal)
                    || Path.GetFileName(path)
                        .StartsWith("Microsoft.Extensions.", StringComparison.Ordinal)
                    || Path.GetFileName(path)
                        is "netstandard.dll"
                            or "Polly.Core.dll"
                            or "MessagePack.dll"
                            or "MessagePack.Annotations.dll"
                )
                .Append(typeof(ObsWebSocketClient).Assembly.Location)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(path => MetadataReference.CreateFromFile(path)),
        ];
}
