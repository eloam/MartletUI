// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;

namespace MartletUI.Views;

/// <summary>
/// Represents views stacked along an axis that scroll when they do not fit.
/// </summary>
/// <remarks>
/// Every child is built, as in a stack. For a long or unbounded collection, use a list, which builds only the rows in
/// view.
/// </remarks>
/// <param name="Axis">The direction in which the children are stacked and scrolled.</param>
/// <param name="Children">The views that scroll.</param>
public sealed record ScrollViewView(Axis Axis, IReadOnlyList<View> Children) : View
{
    /// <summary>
    /// Gets the space between the children, or <see langword="null"/> for the spacing of the theme.
    /// </summary>
    public float? Spacing { get; init; }

    /// <summary>
    /// Gets the alignment of the children on the cross axis.
    /// </summary>
    public Align CrossAlign { get; init; }

    /// <summary>
    /// Gets the scroll position that the scroll view binds, or <see langword="null"/>.
    /// </summary>
    internal ScrollPositionBinding? Position { get; init; }
}
