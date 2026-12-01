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
using Microsoft.CodeAnalysis.Formatting;

namespace MartletUI.CodeFixes;

/// <summary>
/// Provides the code fix "Keep the component in a field" for a component with state created in a view (MVU016):
/// <c>VStack(new Counter())</c> becomes <c>VStack(_counter)</c>, with <c>private readonly Counter _counter = new();</c>.
/// </summary>
/// <remarks>
/// The fix is offered when the arguments of the component do not depend on the view: constants, static members and types
/// only. A component created from an item of a list keeps the advice of the message.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ComponentFieldCodeFixProvider))]
[Shared]
public sealed class ComponentFieldCodeFixProvider : CodeFixProvider
{
    private const string Title = "Keep the component in a field";
    private const string FieldPrefix = "_";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [StateAnalyzer.ComponentCreatedInView.Id];

    /// <inheritdoc/>
    public override FixAllProvider? GetFixAllProvider() => null;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        SemanticModel? model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || model is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
                    .FirstAncestorOrSelf<ObjectCreationExpressionSyntax>() is not { } creation
                || creation.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } owner
                || model.GetTypeInfo(creation, context.CancellationToken).Type is not INamedTypeSymbol component
                || !DependsOnConstantsOnly(creation, model, context.CancellationToken))
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Title,
                    cancellation => MoveAsync(context.Document, owner, creation, FieldName(component, model, creation.SpanStart), cancellation),
                    equivalenceKey: Title),
                diagnostic);
        }
    }

    // A field initializer cannot read the instance, the parameters or the locals of the view.
    private static bool DependsOnConstantsOnly(ObjectCreationExpressionSyntax creation, SemanticModel model, CancellationToken cancellation) =>
        creation.DescendantNodes().OfType<IdentifierNameSyntax>().All(name =>
            model.GetSymbolInfo(name, cancellation).Symbol is null or ITypeSymbol or INamespaceSymbol
                or IFieldSymbol { IsStatic: true } or IPropertySymbol { IsStatic: true } or IMethodSymbol { IsStatic: true })
        && !creation.DescendantNodes().Any(node => node is ThisExpressionSyntax or BaseExpressionSyntax);

    // _counter for a Counter, _counter2 if the name is taken.
    private static string FieldName(INamedTypeSymbol component, SemanticModel model, int position)
    {
        string name = FieldPrefix + char.ToLowerInvariant(component.Name[0]) + component.Name.Substring(1);
        string unique = name;
        for (int i = 2; !model.LookupSymbols(position, name: unique).IsEmpty; i++)
            unique = name + i;
        return unique;
    }

    private static async Task<Document> MoveAsync(
        Document document, TypeDeclarationSyntax owner, ObjectCreationExpressionSyntax creation, string name, CancellationToken cancellation)
    {
        SyntaxNode root = (await document.GetSyntaxRootAsync(cancellation).ConfigureAwait(false))!;

        // private readonly Counter _counter = new(…);
        FieldDeclarationSyntax field = SyntaxFactory.FieldDeclaration(
                SyntaxFactory.VariableDeclaration(creation.Type.WithoutTrivia())
                    .AddVariables(SyntaxFactory.VariableDeclarator(name).WithInitializer(SyntaxFactory.EqualsValueClause(
                        SyntaxFactory.ImplicitObjectCreationExpression(
                            creation.ArgumentList ?? SyntaxFactory.ArgumentList(), creation.Initializer)))))
            .AddModifiers(SyntaxFactory.Token(SyntaxKind.PrivateKeyword), SyntaxFactory.Token(SyntaxKind.ReadOnlyKeyword))
            .WithAdditionalAnnotations(Formatter.Annotation);

        // A component alone as a statement of a block joins it through Show.
        ExpressionSyntax reference = SyntaxFactory.IdentifierName(name);
        if (creation.Parent is ExpressionStatementSyntax)
        {
            reference = SyntaxFactory.InvocationExpression(FactoryNames.Of(ViewBuilderSyntax.ShowName))
                .AddArgumentListArguments(SyntaxFactory.Argument(reference));
        }

        TypeDeclarationSyntax updated = owner.ReplaceNode(creation, reference.WithTriviaFrom(creation));

        // Fields come first: after the last field, or at the start of the type.
        int index = updated.Members.LastIndexOf(member => member is FieldDeclarationSyntax) + 1;
        updated = updated.WithMembers(updated.Members.Insert(index, field));
        return document.WithSyntaxRoot(root.ReplaceNode(owner, updated));
    }
}
