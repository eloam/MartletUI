// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of scroll bars: colors of the thumb and of the track, dimensions, and whether the bars hide.
/// </summary>
/// <remarks>
/// While <see cref="AutoHide"/> is <see langword="true"/>, the bars float over the content and stay thin
/// (<see cref="CollapsedThickness"/>) until the pointer rests on them; otherwise, they take their own space beside the
/// content, at their full <see cref="Thickness"/>.
/// </remarks>
public sealed record ScrollBarTheme
{
    /// <summary>
    /// Gets the standard look of scroll bars.
    /// </summary>
    public static readonly ScrollBarTheme Default = new();

    /// <summary>
    /// Gets the color of the thumb at rest.
    /// </summary>
    public ColorValue Thumb { get; init; } = ColorRole.FieldBorder;

    /// <summary>
    /// Gets the color of the thumb under the pointer.
    /// </summary>
    public ColorValue ThumbHover { get; init; } = ColorRole.TextMuted;

    /// <summary>
    /// Gets the color of the thumb while it is dragged.
    /// </summary>
    public ColorValue ThumbPressed { get; init; } = ColorRole.Text;

    /// <summary>
    /// Gets the color of the track, drawn while the bar is at its full thickness.
    /// </summary>
    public ColorValue Track { get; init; } = Color.Transparent;

    /// <summary>
    /// Gets the thickness of a bar.
    /// </summary>
    public float Thickness { get; init; } = 10;

    /// <summary>
    /// Gets the thickness of the thumb while the bar hides, at the outer edge of the bar.
    /// </summary>
    public float CollapsedThickness { get; init; } = 4;

    /// <summary>
    /// Gets the shortest length of the thumb, however long the content.
    /// </summary>
    public float MinThumbLength { get; init; } = 24;

    /// <summary>
    /// Gets the corner radius of the thumb and of the track.
    /// </summary>
    public float Radius { get; init; } = 5;

    /// <summary>
    /// Gets a value indicating whether the bars float over the content and stay thin until the pointer rests on them.
    /// </summary>
    public bool AutoHide { get; init; } = true;
}
