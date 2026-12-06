// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Widgets;

/// <summary>
/// Provides the rows of a list or the children of a scroll view that a scroll position names by their keys.
/// </summary>
internal interface IScrollTargets
{
    /// <summary>
    /// Gets the rows that have controls now, in their order along the axis.
    /// </summary>
    /// <remarks>
    /// A list has controls for the rows in view and a few around them; a scroll view, for all its children.
    /// </remarks>
    public IEnumerable<ScrollTarget> Built { get; }

    /// <summary>
    /// Returns the row with a key, built first if it has no controls.
    /// </summary>
    /// <param name="key">The key of the row.</param>
    /// <returns>The row, or <see langword="null"/> if no row has the key.</returns>
    public ScrollTarget? Find(object key);
}
