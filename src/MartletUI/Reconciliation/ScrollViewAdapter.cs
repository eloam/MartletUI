// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays <c>ScrollView</c> with a <see cref="MartletScrollView"/>, whose content is a stack along its axis and whose
/// scroll bars follow the theme.
/// </summary>
/// <remarks>
/// As in SwiftUI, the children of a scroll view are stacked implicitly: the content is a <see cref="StackView"/> with the
/// axis, the spacing and the alignment of the scroll view, applied as its only child.
/// </remarks>
internal sealed class ScrollViewAdapter : ViewAdapter<ScrollViewView, MartletScrollView>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly ScrollViewAdapter Instance = new();

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, MartletScrollView scroll, ScrollViewView view, ViewEnvironment environment)
    {
        scroll.Axis = view.Axis;
        scroll.AllowAutoHide = environment.Theme.ScrollBar.AutoHide;
        scroll.BarLook = ScrollBarLook.Of(environment.Theme);
        StackView stack = new(view.Axis, view.Children) { Spacing = view.Spacing, CrossAlign = view.CrossAlign };
        Node content = reconciler.ReconcileChildren(node, [stack], environment.ForContentOf(view))[0];
        scroll.Show(content.Root);
        scroll.BindPosition(view.Position, KeyedChildren.Of(content, view.Children), reconciler.Run);
    }

    /// <summary>
    /// Returns the flexibility of a scroll view, as in SwiftUI: it fills the space it is given, except a horizontal scroll
    /// view, which takes the height of its content.
    /// </summary>
    /// <param name="node">The node of the scroll view.</param>
    /// <param name="view">The view of the scroll view.</param>
    /// <returns>Whether the scroll view fills the available width and height.</returns>
    protected override (bool Width, bool Height) FlexOf(Node node, ScrollViewView view) =>
        (true, view.Axis == Primitives.Axis.Vertical);
}
