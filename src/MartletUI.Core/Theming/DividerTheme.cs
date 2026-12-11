// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of <c>Divider</c> lines.
/// </summary>
public sealed record DividerTheme
{
    /// <summary>
    /// Gets the standard look of dividers.
    /// </summary>
    public static readonly DividerTheme Default = new();

    /// <summary>
    /// Gets the color of the line.
    /// </summary>
    public ColorValue Color { get; init; } = ColorRole.Border;

    /// <summary>
    /// Gets the thickness of the line.
    /// </summary>
    public float Thickness { get; init; } = 1;
}
