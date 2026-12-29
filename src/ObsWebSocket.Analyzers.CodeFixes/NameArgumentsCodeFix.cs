using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace ObsWebSocket.Analyzers.CodeFixes;

/// <summary>Writes the names of the arguments of a request.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp)]
[Shared]
public sealed class NameArgumentsCodeFix : CodeFixProvider
{
    private const string Title = "Name the arguments";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [Rules.NameArguments.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root = await context
            .Document.GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(false);
        if (
            root
                ?.FindNode(context.Span)
                .FirstAncestorOrSelf<BaseObjectCreationExpressionSyntax>(creation =>
                    creation.ArgumentList?.Span.Contains(context.Span) is true
                ) is
            { ArgumentList: { } arguments } found
        )
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    stop => NameAsync(context.Document, root, found, arguments, stop),
                    Title
                ),
                context.Diagnostics
            );
        }
    }

    private static async Task<Document> NameAsync(
        Document document,
        SyntaxNode root,
        BaseObjectCreationExpressionSyntax creation,
        ArgumentListSyntax arguments,
        CancellationToken cancellationToken
    )
    {
        SemanticModel? model = await document
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);
        if (model?.GetOperation(creation, cancellationToken) is not IObjectCreationOperation data)
        {
            return document;
        }

        var names = data
            .Arguments.Where(argument => argument.ArgumentKind is ArgumentKind.Explicit)
            .ToDictionary(argument => argument.Syntax, argument => argument.Parameter?.Name);
        ArgumentListSyntax named = arguments.ReplaceNodes(
            arguments.Arguments.Where(argument => argument.NameColon is null),
            (argument, _) =>
                names.TryGetValue(argument, out string? name) && name is not null
                    ? argument
                        .WithoutLeadingTrivia()
                        .WithNameColon(
                            SyntaxFactory.NameColon(name).WithTrailingTrivia(SyntaxFactory.Space)
                        )
                        .WithLeadingTrivia(argument.GetLeadingTrivia())
                    : argument
        );
        return document.WithSyntaxRoot(root.ReplaceNode(arguments, named));
    }
}
