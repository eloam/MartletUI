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
/// Provides the code fix "Read the value" for a binding converted to text (MVU019): <c>Bind.Count.ToString()</c>
/// becomes <c>Count.ToString()</c>, <c>$"{todo.Bind.Title}"</c> becomes <c>$"{todo.Title}"</c>, and any other binding
/// is read through its <c>Value</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ReadValueCodeFixProvider))]
[Shared]
public sealed class ReadValueCodeFixProvider : CodeFixProvider
{
    private const string Title = "Read the value";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StateAnalyzer.BindingAsText.Id];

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
            // The analyzer gives the expression that reads the value: it knows which bindings are generated.
            if (!diagnostic.Properties.TryGetValue(StateAnalyzer.ReadExpressionKey, out string? read) || read is null
                || root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not ExpressionSyntax binding)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(Title, cancellation => ReplaceAsync(context.Document, binding, read, cancellation), equivalenceKey: Title),
                diagnostic);
        }
    }

    private static async Task<Document> ReplaceAsync(Document document, ExpressionSyntax binding, string read, CancellationToken cancellation)
    {
        SyntaxNode root = (await document.GetSyntaxRootAsync(cancellation).ConfigureAwait(false))!;
        ExpressionSyntax value = SyntaxFactory.ParseExpression(read).WithTriviaFrom(binding);
        return document.WithSyntaxRoot(root.ReplaceNode(binding, value));
    }
}
