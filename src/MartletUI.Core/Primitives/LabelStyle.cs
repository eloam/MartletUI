// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Primitives;

/// <summary>
/// Specifies which parts of a <c>Label</c>, or of a button with an icon, are shown.
/// </summary>
public enum LabelStyle
{
    /// <summary>
    /// The icon, then the title.
    /// </summary>
    TitleAndIcon,

    /// <summary>
    /// The icon alone; the title still names the button for assistive technologies.
    /// </summary>
    IconOnly,

    /// <summary>
    /// The title alone.
    /// </summary>
    TitleOnly,
}
