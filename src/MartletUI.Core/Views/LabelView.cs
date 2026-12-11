// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Represents an icon followed by a title.
/// </summary>
/// <param name="Title">The title.</param>
/// <param name="Icon">The icon.</param>
public sealed record LabelView(string Title, Svg Icon) : View;
