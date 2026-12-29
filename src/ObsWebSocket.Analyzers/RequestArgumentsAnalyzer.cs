using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace ObsWebSocket.Analyzers;

/// <summary>Reports arguments without a name when the data of a request is created.</summary>
/// <remarks>A single argument for a required parameter may go without: the required ones come first.</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RequestArgumentsAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [Rules.NameArguments];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(Analyze, OperationKind.ObjectCreation);
    }

    private static void Analyze(OperationAnalysisContext context)
    {
        var creation = (IObjectCreationOperation)context.Operation;
        if (
            creation.Constructor?.ContainingType is not { } type
            || !type.Name.EndsWith("RequestData", StringComparison.Ordinal)
            || !type.ContainingNamespace.IsNamed("ObsWebSocket.Core.Protocol.Requests")
        )
        {
            return;
        }

        IArgumentOperation[] unnamed =
        [
            .. creation.Arguments.Where(argument =>
                argument.ArgumentKind is ArgumentKind.Explicit
                && argument.Syntax is ArgumentSyntax { NameColon: null }
            ),
        ];
        bool isClear =
            unnamed.Length == 0
            || (unnamed.Length == 1 && unnamed[0].Parameter is { IsOptional: false });
        if (!isClear)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(Rules.NameArguments, unnamed[0].Syntax.GetLocation(), type.Name)
            );
        }
    }
}
