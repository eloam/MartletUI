// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of icons, alone or beside a title.
/// </summary>
public sealed record IconTheme
{
    /// <summary>
    /// Gets the standard look of icons.
    /// </summary>
    public static readonly IconTheme Default = new();

    /// <summary>
    /// Gets the side of an icon, relative to the font size of the text around it.
    /// </summary>
    public float Scale { get; init; } = 1.2f;

    /// <summary>
    /// Gets the space between the icon and the title of a <c>Label</c>, or of a button with an icon.
    /// </summary>
    public float Spacing { get; init; } = 6;
}
