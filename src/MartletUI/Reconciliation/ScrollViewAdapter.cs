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
        Theme theme = environment.Theme;
        ScrollBarTheme bars = theme.ScrollBar;
        scroll.Axis = view.Axis;
        scroll.AllowAutoHide = bars.AutoHide;
        scroll.BarLook = new ScrollBarLook(
            theme[bars.Thumb],
            theme[bars.ThumbHover],
            theme[bars.ThumbPressed],
            theme[bars.Track],
            bars.Thickness,
            bars.CollapsedThickness,
            bars.MinThumbLength,
            bars.Radius);

        // The content inherits the text style of the scroll view (.Font and .Foreground set on it).
        ViewEnvironment content = environment with
        {
            Font = environment.FontFor(view),
            Foreground = environment.ForegroundFor(view),
        };
        StackView stack = new(view.Axis, view.Children) { Spacing = view.Spacing, CrossAlign = view.CrossAlign };
        scroll.Show(reconciler.ReconcileChildren(node, [stack], content)[0].Root);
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
