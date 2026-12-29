using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace ObsWebSocket.Analyzers;

/// <summary>Reports what does not work with the way a batch is carried out, when the call says which.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BatchAnalyzer : DiagnosticAnalyzer
{
    private const string Realtime = "SerialRealtime";
    private const string Frame = "SerialFrame";
    private const string Parallel = "Parallel";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [Rules.ParallelRead, Rules.Sleep];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(Analyze, OperationKind.Invocation);
    }

    private static void Analyze(OperationAnalysisContext context)
    {
        var call = (IInvocationOperation)context.Operation;
        if (IsMethod(call, "BatchResults", "Get") || IsMethod(call, "BatchResults", "TryGet"))
        {
            AnalyzeRead(context, call);
        }
        else if (IsMethod(call, "ObsWebSocketClient", "CallBatchAsync"))
        {
            AnalyzeSleeps(context, call);
        }
    }

    private static void AnalyzeRead(OperationAnalysisContext context, IInvocationOperation read)
    {
        IOperation? results = read.Instance is ILocalReferenceOperation local
            ? InitialValueOf(local)
            : read.Instance;
        if (SourceOf(results) is { } batch && ExecutionTypeOf(batch) == Parallel)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    Rules.ParallelRead,
                    read.Syntax.GetLocation(),
                    read.TargetMethod.Name
                )
            );
        }
    }

    private static void AnalyzeSleeps(OperationAnalysisContext context, IInvocationOperation batch)
    {
        if (ExecutionTypeOf(batch) is not { } type)
        {
            return;
        }

        foreach (IInvocationOperation sleep in SleepsOf(batch))
        {
            string? problem = type switch
            {
                Parallel => "A parallel batch cannot sleep",
                Realtime when !Sets(sleep, "sleepMillis") =>
                    "A batch of type SerialRealtime sleeps for sleepMillis",
                Frame when !Sets(sleep, "sleepFrames") =>
                    "A batch of type SerialFrame sleeps for sleepFrames",
                _ => null,
            };
            if (problem is not null)
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(Rules.Sleep, sleep.Syntax.GetLocation(), problem)
                );
            }
        }
    }

    /// <summary>Finds the sleeps a batch has, whether a callback adds them or they are added to a builder before.</summary>
    private static IEnumerable<IInvocationOperation> SleepsOf(IInvocationOperation batch)
    {
        IOperation? requests = batch
            .Arguments.FirstOrDefault(argument => argument.Parameter?.Ordinal == 0)
            ?.Value.WithoutConversions();
        return requests switch
        {
            IDelegateCreationOperation callback => Sleeps(callback),
            ILocalReferenceOperation builder => Sleeps(Root(batch))
                .Where(sleep =>
                    sleep.Instance
                        is IPropertyReferenceOperation { Instance: ILocalReferenceOperation local }
                    && SymbolEqualityComparer.Default.Equals(local.Local, builder.Local)
                ),
            _ => [],
        };

        static IEnumerable<IInvocationOperation> Sleeps(IOperation within) =>
            within
                .Descendants()
                .OfType<IInvocationOperation>()
                .Where(call => IsMethod(call, "GeneralBatchGroup", "Sleep"));
    }

    // Data that comes from elsewhere counts as right.
    private static bool Sets(IInvocationOperation sleep, string field) =>
        sleep.Arguments.Length == 0
        || sleep.Arguments[0].Value.WithoutConversions() is not IObjectCreationOperation data
        || data.Arguments.Any(argument =>
            argument.ArgumentKind is ArgumentKind.Explicit && argument.Parameter?.Name == field
        )
        || data
            .Initializer?.Initializers.OfType<ISimpleAssignmentOperation>()
            .Any(assignment =>
                assignment.Target is IPropertyReferenceOperation { Property.Name: { } name }
                && string.Equals(name, field, StringComparison.OrdinalIgnoreCase)
            )
            is true;

    /// <summary>Gets how a batch is carried out, or null when the call does not say so by name.</summary>
    private static string? ExecutionTypeOf(IInvocationOperation batch)
    {
        IArgumentOperation? argument = batch.Arguments.FirstOrDefault(argument =>
            argument.Parameter?.Name is "executionType"
        );
        IOperation? value = argument?.Value.WithoutConversions();
        return argument switch
        {
            null => null,
            { ArgumentKind: ArgumentKind.DefaultValue } => Realtime,
            _ when value?.ConstantValue is { HasValue: true, Value: null } => Realtime,
            _ when value is IFieldReferenceOperation { Field: { IsConst: true, Name: { } name } } =>
                name,
            _ => null,
        };
    }

    private static IInvocationOperation? SourceOf(IOperation? results) =>
        results?.WithoutConversions() switch
        {
            IAwaitOperation wait => SourceOf(wait.Operation),
            IInvocationOperation { TargetMethod.Name: "ConfigureAwait" } call => SourceOf(
                call.Instance
            ),
            IInvocationOperation call when IsMethod(call, "ObsWebSocketClient", "CallBatchAsync") =>
                call,
            _ => null,
        };

    private static IOperation? InitialValueOf(ILocalReferenceOperation reference)
    {
        IOperation[] all = [.. Root(reference).Descendants()];
        bool changes = all.OfType<IAssignmentOperation>()
            .Any(assignment =>
                assignment.Target is ILocalReferenceOperation target
                && SymbolEqualityComparer.Default.Equals(target.Local, reference.Local)
            );
        return changes
            ? null
            : all.OfType<IVariableDeclaratorOperation>()
                .FirstOrDefault(declarator =>
                    SymbolEqualityComparer.Default.Equals(declarator.Symbol, reference.Local)
                )
                ?.Initializer?.Value;
    }

    private static IOperation Root(IOperation operation)
    {
        while (operation.Parent is { } parent)
        {
            operation = parent;
        }

        return operation;
    }

    private static bool IsMethod(IInvocationOperation call, string type, string method) =>
        call.TargetMethod.Name == method
        && call.TargetMethod.ContainingType.Name == type
        && call.TargetMethod.ContainingNamespace.IsNamed("ObsWebSocket.Core");
}
