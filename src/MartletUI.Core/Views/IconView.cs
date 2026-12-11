// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Represents an icon, in the color of the text around it and in proportion to its size.
/// </summary>
/// <param name="Drawing">The SVG of the icon.</param>
public sealed record IconView(Svg Drawing) : View;
