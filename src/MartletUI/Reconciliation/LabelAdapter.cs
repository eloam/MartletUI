// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Panels;
using MartletUI.Primitives;
using MartletUI.Theming;
using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays a <c>Label</c> with a row: its icon, then its title, spaced by the theme (<see cref="IconTheme.Spacing"/>),
/// or only one of them (<c>.LabelStyle(…)</c>).
/// </summary>
internal sealed class LabelAdapter : ViewAdapter<LabelView, FlexStack>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly LabelAdapter Instance = new();

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, FlexStack row, LabelView view, ViewEnvironment environment)
    {
        row.Axis = Axis.Horizontal;
        row.Spacing = environment.Theme.Icon.Spacing;
        row.CrossAlign = Align.Center;

        LabelStyle style = environment.LabelStyleFor(view);
        List<View> children = [];
        if (style != LabelStyle.TitleOnly)
        {
            children.Add(Ui.Icon(view.Icon));
        }

        if (style != LabelStyle.IconOnly)
        {
            children.Add(Ui.Text(view.Title));
        }

        ControlTree.Arrange(row.Children, reconciler.ReconcileChildren(node, children, environment.ForContentOf(view)));
    }
}
