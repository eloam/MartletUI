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
using Microsoft.CodeAnalysis.Simplification;

namespace MartletUI.CodeFixes;

/// <summary>
/// Provides the code fix "Use 'StateList'" for a list displayed by a view and changed in place (MVU011):
/// <c>List&lt;string&gt; Tags { get; } = [];</c> becomes <c>StateList&lt;string&gt; Tags { get; } = [];</c>.
/// </summary>
/// <remarks>
/// The fix is offered for a field or a property of type <c>List&lt;T&gt;</c> declared in the same document, whose
/// initializer, if any, is a collection expression or a creation without arguments. A <c>[State]</c> property, an array
/// or another collection keeps the advice of the message: their users may need more than a type change.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StateListCodeFixProvider))]
[Shared]
public sealed class StateListCodeFixProvider : CodeFixProvider
{
    private const string Title = "Use 'StateList'";
    private const string ListTypeName = "System.Collections.Generic.List<T>";
    private const string StateListTypeName = "global::MartletUI.State.StateList";
    private const string StateAttributeName = "MartletUI.State.StateAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StateAnalyzer.UnobservedList.Id];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        SemanticModel? model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (ListOf(root.FindNode(diagnostic.Location.SourceSpan), model, context.CancellationToken) is not { } list
                || Declaration(list, root, context.CancellationToken) is not { } declaration)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(Title, cancellation => ReplaceAsync(context.Document, declaration, cancellation), equivalenceKey: Title),
                diagnostic);
        }
    }

    // The field or property of type List<T> that the reported statement changes in place (Tags.Add(x), Tags[0] = x).
    private static ISymbol? ListOf(SyntaxNode changed, SemanticModel model, CancellationToken cancellation) =>
        changed.DescendantNodesAndSelf().OfType<ExpressionSyntax>()
            .Select(expression => model.GetSymbolInfo(expression, cancellation).Symbol)
            .FirstOrDefault(symbol => symbol switch
            {
                IFieldSymbol field => IsList(field.Type),
                IPropertySymbol { IsIndexer: false } property =>
                    IsList(property.Type) && !property.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == StateAttributeName),
                _ => false,
            });

    private static bool IsList(ITypeSymbol type) => type.OriginalDefinition.ToDisplayString() == ListTypeName;

    // The type and the initializer of the declaration, when it is in this document and its initializer suits a state list.
    private static (TypeSyntax Type, ExpressionSyntax? Initializer)? Declaration(ISymbol list, SyntaxNode root, CancellationToken cancellation)
    {
        SyntaxNode? syntax = list.DeclaringSyntaxReferences
            .Where(reference => reference.SyntaxTree == root.SyntaxTree)
            .Select(reference => reference.GetSyntax(cancellation))
            .FirstOrDefault();
        (TypeSyntax? type, ExpressionSyntax? initializer) = syntax switch
        {
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1 } variables } variable =>
                (variables.Type, variable.Initializer?.Value),
            PropertyDeclarationSyntax property => (property.Type, property.Initializer?.Value),
            _ => default,
        };
        bool fits = initializer is null or CollectionExpressionSyntax
            or BaseObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: 0 } or BaseObjectCreationExpressionSyntax { ArgumentList: null };
        return type is GenericNameSyntax && fits ? (type, initializer) : null;
    }

    private static async Task<Document> ReplaceAsync(
        Document document, (TypeSyntax Type, ExpressionSyntax? Initializer) declaration, CancellationToken cancellation)
    {
        SyntaxNode root = (await document.GetSyntaxRootAsync(cancellation).ConfigureAwait(false))!;
        TypeArgumentListSyntax items = ((GenericNameSyntax)declaration.Type).TypeArgumentList;
        TypeSyntax stateList = SyntaxFactory.ParseTypeName(StateListTypeName + items.ToString())
            .WithAdditionalAnnotations(Simplifier.Annotation)
            .WithTriviaFrom(declaration.Type);

        // new List<string>() becomes new(), which builds the declared type.
        return document.WithSyntaxRoot(root.ReplaceNodes(
            [declaration.Type, .. declaration.Initializer is ObjectCreationExpressionSyntax creation ? [creation] : (SyntaxNode[])[]],
            (original, _) => original == declaration.Type
                ? stateList
                : SyntaxFactory.ImplicitObjectCreationExpression().WithTriviaFrom(original)));
    }
}
