// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Panels;
using MartletUI.Theming;
using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays a <c>Toolbar</c> with a <see cref="FlexStack"/>: a row that fills the width, whose title takes the place of
/// its first <c>Spacer()</c>, or the end of the row, and is centered in the bar as far as its neighbors allow.
/// </summary>
internal sealed class ToolbarAdapter : ViewAdapter<ToolbarView, FlexStack>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly ToolbarAdapter Instance = new();

    // Keeps the place of the title apart from those of the views of the bar, which keep theirs when it appears.
    private const string TitleKey = "~title";

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, FlexStack row, ToolbarView view, ViewEnvironment environment)
    {
        row.Axis = Primitives.Axis.Horizontal;
        row.Spacing = view.Spacing ?? environment.Theme.Spacing;
        row.CrossAlign = view.CrossAlign;

        View? title = view.Title is { } content ? Ui.ZStack(content) with { Key = TitleKey, Grow = 1 } : null;
        IReadOnlyList<View> children = title is null ? view.Children : WithTitle(view.Children, title);
        ControlTree.Arrange(row.Children, reconciler.ReconcileChildren(node, children, environment.ForContentOf(view)));
        foreach (Node child in node.Children)
        {
            Flex.SetCentered(child.Root, title is not null && ReferenceEquals(child.View, title));
        }
    }

    /// <inheritdoc/>
    protected override (bool Width, bool Height) FlexOf(Node node, ToolbarView view) =>
        (true, node.Children.Any(c => c.FillHeight));

    private static View[] WithTitle(IReadOnlyList<View> children, View title)
    {
        View[] before = [.. children.TakeWhile(child => child is not SpacerView)];
        return [.. before, title, .. children.Skip(before.Length + 1)];
    }
}
