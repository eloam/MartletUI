// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the look of the scroll bars of a scroll view, resolved from the theme of its branch.
/// </summary>
/// <param name="Thumb">The color of the thumb at rest.</param>
/// <param name="ThumbHover">The color of the thumb under the pointer.</param>
/// <param name="ThumbPressed">The color of the thumb while it is dragged.</param>
/// <param name="Track">The color of the track, while the bar is at its full thickness.</param>
/// <param name="Thickness">The thickness of a bar.</param>
/// <param name="CollapsedThickness">The thickness of the thumb while the bar hides.</param>
/// <param name="MinThumbLength">The shortest length of the thumb.</param>
/// <param name="Radius">The corner radius of the thumb and of the track.</param>
internal sealed record ScrollBarLook(
    Primitives.Color Thumb,
    Primitives.Color ThumbHover,
    Primitives.Color ThumbPressed,
    Primitives.Color Track,
    double Thickness,
    double CollapsedThickness,
    double MinThumbLength,
    double Radius)
{
    /// <summary>
    /// Returns the look of the scroll bars of a branch, from its theme (<see cref="Theme.ScrollBar"/>).
    /// </summary>
    /// <param name="theme">The resolved theme of the branch.</param>
    /// <returns>The look of the scroll bars.</returns>
    public static ScrollBarLook Of(Theme theme)
    {
        ScrollBarTheme bars = theme.ScrollBar;
        return new(
            theme[bars.Thumb],
            theme[bars.ThumbHover],
            theme[bars.ThumbPressed],
            theme[bars.Track],
            bars.Thickness,
            bars.CollapsedThickness,
            bars.MinThumbLength,
            bars.Radius);
    }
}
