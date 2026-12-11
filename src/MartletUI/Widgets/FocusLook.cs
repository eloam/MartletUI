// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the look of the keyboard focus of a control, resolved from the theme of its branch.
/// </summary>
/// <param name="Color">The color of the ring.</param>
/// <param name="Thickness">The thickness of the ring.</param>
/// <param name="Gap">The space between the control and the ring.</param>
/// <param name="Radius">The corner radius of the control, which the ring follows.</param>
internal sealed record FocusLook(Primitives.Color Color, double Thickness, double Gap, double Radius)
{
    /// <summary>
    /// Returns the look of the focus of a control, from its theme (<see cref="Theme.Focus"/>).
    /// </summary>
    /// <param name="theme">The resolved theme of the branch.</param>
    /// <param name="radius">The corner radius of the control.</param>
    /// <returns>The look of the focus.</returns>
    public static FocusLook Of(Theme theme, double radius)
    {
        FocusTheme focus = theme.Focus;
        return new(theme[focus.Color], focus.Thickness, focus.Gap, radius);
    }
}
