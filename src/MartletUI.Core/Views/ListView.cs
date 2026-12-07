// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;

namespace MartletUI.Views;

/// <summary>
/// Represents rows stacked along an axis that scroll, each built only while it is in view.
/// </summary>
/// <remarks>
/// Each child is a row: a <c>ForEach</c> gives one row per item. The rows are laid out as the children of a stack.
/// </remarks>
/// <param name="Axis">The direction in which the rows are stacked and scrolled.</param>
/// <param name="Children">The rows.</param>
public sealed record ListView(Axis Axis, IReadOnlyList<View> Children) : View
{
    /// <summary>
    /// Gets the space between the rows, or <see langword="null"/> for the spacing of the theme.
    /// </summary>
    public float? Spacing { get; init; }

    /// <summary>
    /// Gets the alignment of the rows on the cross axis.
    /// </summary>
    public Align CrossAlign { get; init; }

    /// <summary>
    /// Gets the scroll position that the list binds, or <see langword="null"/>.
    /// </summary>
    internal ScrollPositionBinding? Position { get; init; }
}
