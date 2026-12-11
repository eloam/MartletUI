// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of clickable views (<c>.OnTap</c>).
/// </summary>
/// <remarks>
/// Hover and pressed states are drawn with an overlay of the theme text color: it darkens a light theme and lightens a
/// dark one.
/// </remarks>
public sealed record TapTheme
{
    /// <summary>
    /// Gets the standard look of clickable views.
    /// </summary>
    public static readonly TapTheme Default = new();

    /// <summary>
    /// Gets the opacity of the overlay when the pointer is over the view, from 0 to 1.
    /// </summary>
    public float HoverOverlay { get; init; } = 0.04f;

    /// <summary>
    /// Gets the opacity of the overlay while the view is pressed, from 0 to 1.
    /// </summary>
    public float PressedOverlay { get; init; } = 0.08f;
}
