// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Theming;

/// <summary>
/// Represents the colors of a toolbar style.
/// </summary>
/// <param name="Background">The background color.</param>
/// <param name="Foreground">The color of the title and of the other texts, or <see langword="null"/> for the text color
/// around the toolbar; buttons keep the colors of their own style.</param>
/// <param name="BorderColor">The border color, or <see langword="null"/> for no border.</param>
public sealed record ToolbarVariant(
    ColorValue Background,
    ColorValue? Foreground = null,
    ColorValue? BorderColor = null);
