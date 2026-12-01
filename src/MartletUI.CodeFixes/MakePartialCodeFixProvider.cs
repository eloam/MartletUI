// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Composition;
using System.Linq;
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
/// Provides the code fix "Make 'partial'" for a <c>[State]</c> property that is not <see langword="partial"/> (MVU001) and
/// for a type that declares state properties without being <see langword="partial"/> (MVU002).
/// </summary>
/// <remarks>
/// For a property, the fix also makes its containing types <see langword="partial"/>, so that the state compiles at once.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakePartialCodeFixProvider))]
[Shared]
public sealed class MakePartialCodeFixProvider : CodeFixProvider
{
    private const string Title = "Make 'partial'";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [StateAnalyzer.NotPartialProperty.Id, StateAnalyzer.NotPartialType.Id];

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
            SyntaxNode? declaration = root.FindToken(diagnostic.Location.SourceSpan.Start).Parent;
            MemberDeclarationSyntax[] targets = declaration switch
            {
                PropertyDeclarationSyntax property =>
                    [property, .. property.Ancestors().OfType<TypeDeclarationSyntax>()],
                TypeDeclarationSyntax type => [type],
                _ => [],
            };
            if (targets.Length == 0)
                continue;

            context.RegisterCodeFix(
                CodeAction.Create(Title, cancellation => MakePartialAsync(context.Document, targets, cancellation), equivalenceKey: Title),
                diagnostic);
        }
    }

    private static async Task<Document> MakePartialAsync(
        Document document, MemberDeclarationSyntax[] targets, CancellationToken cancellation)
    {
        SyntaxNode root = (await document.GetSyntaxRootAsync(cancellation).ConfigureAwait(false))!;
        root = root.ReplaceNodes(
            targets.Where(target => !target.Modifiers.Any(SyntaxKind.PartialKeyword)),
            (_, rewritten) => AddPartial(rewritten));
        return document.WithSyntaxRoot(root);
    }

    // 'partial' comes last, right before 'class' or the type of a property. Without other modifiers, it takes the leading
    // trivia (indentation, comments) of the token that follows the attributes.
    private static MemberDeclarationSyntax AddPartial(MemberDeclarationSyntax member)
    {
        SyntaxToken partial = SyntaxFactory.Token(SyntaxKind.PartialKeyword).WithTrailingTrivia(SyntaxFactory.Space);
        if (member.Modifiers.Count > 0)
            return member.WithModifiers(member.Modifiers.Add(partial));

        SyntaxToken next = member.AttributeLists.Count > 0
            ? member.AttributeLists.Last().GetLastToken().GetNextToken()
            : member.GetFirstToken();
        MemberDeclarationSyntax moved = member.ReplaceToken(next, next.WithLeadingTrivia());
        return moved.WithModifiers(SyntaxFactory.TokenList(partial.WithLeadingTrivia(next.LeadingTrivia)));
    }
}
