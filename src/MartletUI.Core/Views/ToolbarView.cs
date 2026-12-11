// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Represents a bar of views side by side, with an optional title in its center.
/// </summary>
/// <remarks>
/// The bar is a row with a height, a padding and a background, which modifiers replace.
/// </remarks>
/// <param name="Children">The views of the bar, from left to right.</param>
public sealed record ToolbarView(IReadOnlyList<View> Children) : View
{
    private const float DefaultHeight = 44;
    private const float DefaultInset = 8;

    /// <summary>
    /// Gets the view in the center of the bar, or <see langword="null"/> for none.
    /// </summary>
    public View? Title { get; init; }

    /// <summary>
    /// Gets the space between the views, or <see langword="null"/> for the spacing of the theme.
    /// </summary>
    public float? Spacing { get; init; }

    /// <summary>
    /// Gets the vertical alignment of the views in the bar.
    /// </summary>
    public Align CrossAlign { get; init; } = Align.Center;

    /// <summary>
    /// Creates a bar with its default look.
    /// </summary>
    /// <param name="children">The views of the bar, from left to right.</param>
    /// <returns>The bar.</returns>
    internal static ToolbarView Of(IReadOnlyList<View> children) => new(children)
    {
        Height = DefaultHeight,
        Padding = new Thickness(DefaultInset, 0),
        Background = ColorRole.Surface,
    };
}
