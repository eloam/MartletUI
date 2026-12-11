// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of the keyboard focus: the ring around a button or a checkbox reached with the Tab key.
/// </summary>
/// <remarks>
/// A text field shows its focus with its border instead (<see cref="TextFieldTheme.FocusBorderColor"/>). A click does
/// not show the ring.
/// </remarks>
public sealed record FocusTheme
{
    /// <summary>
    /// Gets the standard look of the keyboard focus.
    /// </summary>
    public static readonly FocusTheme Default = new();

    /// <summary>
    /// Gets the color of the ring.
    /// </summary>
    public ColorValue Color { get; init; } = ColorRole.Accent;

    /// <summary>
    /// Gets the thickness of the ring; 0 shows no ring.
    /// </summary>
    public float Thickness { get; init; } = 2;

    /// <summary>
    /// Gets the space between the control and the ring.
    /// </summary>
    public float Gap { get; init; } = 2;
}
