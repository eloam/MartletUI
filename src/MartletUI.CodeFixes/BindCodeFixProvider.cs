// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using MartletUI.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MartletUI.CodeFixes;

/// <summary>
/// Provides the code fix "Use the binding" for state passed to a control without its binding (MVU012):
/// <c>TextField(Draft)</c> becomes <c>TextField(Bind.Draft)</c>, and <c>Checkbox(todo.Done)</c> becomes
/// <c>Checkbox(todo.Bind.Done)</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(BindCodeFixProvider))]
[Shared]
public sealed class BindCodeFixProvider : CodeFixProvider
{
    private const string Title = "Use the binding";
    private const string BindName = "Bind";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StateAnalyzer.UnboundState.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan) is not ArgumentSyntax argument || Bound(argument.Expression) is not { } bound)
                continue;

            context.RegisterCodeFix(
                CodeAction.Create(Title, cancellation => ReplaceAsync(context.Document, argument.Expression, bound, cancellation), equivalenceKey: Title),
                diagnostic);
        }
    }

    // Draft → Bind.Draft; todo.Done → todo.Bind.Done.
    private static ExpressionSyntax? Bound(ExpressionSyntax state) => state switch
    {
        IdentifierNameSyntax name => SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression, SyntaxFactory.IdentifierName(BindName), name.WithoutTrivia()),
        MemberAccessExpressionSyntax member => member.WithExpression(SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression, member.Expression, SyntaxFactory.IdentifierName(BindName))),
        _ => null,
    };

    private static async Task<Document> ReplaceAsync(
        Document document, ExpressionSyntax state, ExpressionSyntax bound, CancellationToken cancellation)
    {
        SyntaxNode root = (await document.GetSyntaxRootAsync(cancellation).ConfigureAwait(false))!;
        return document.WithSyntaxRoot(root.ReplaceNode(state, bound.WithTriviaFrom(state)));
    }
}
