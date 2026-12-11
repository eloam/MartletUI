// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace MartletUI.Rendering;

/// <summary>
/// Represents a shape of an SVG.
/// </summary>
/// <param name="Outline">The outline of the shape.</param>
/// <param name="Style">The way the shape is painted.</param>
internal sealed record SvgShape(Geometry Outline, SvgStyle Style)
{
    /// <summary>
    /// Draws the shape.
    /// </summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="color">The color of the shape.</param>
    public void Draw(DrawingContext context, Color color)
    {
        ImmutableSolidColorBrush? fill = Style.IsFilled
            ? new ImmutableSolidColorBrush(color, Style.Opacity * Style.FillOpacity)
            : null;
        ImmutablePen? line = Style.IsStroked
            ? new ImmutablePen(
                new ImmutableSolidColorBrush(color, Style.Opacity * Style.StrokeOpacity),
                Style.LineWidth,
                dashStyle: null,
                Style.LineCap,
                Style.LineJoin,
                Style.MiterLimit)
            : null;
        using (context.PushTransform(Style.Transform))
        {
            context.DrawGeometry(fill, line, Outline);
        }
    }
}
