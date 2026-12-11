// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using MartletUI.Reconciliation;
using MartletUI.Rendering;
using MartletUI.Views;

namespace MartletUI.Widgets;

/// <summary>
/// Represents an icon, scaled to the size of the control.
/// </summary>
internal sealed class IconGlyph : Control
{
    private Svg? _svg;
    private SvgDrawing? _drawing;
    private double _side;

    /// <summary>
    /// Gets the color of the icon.
    /// </summary>
    public Primitives.Color Color { get; private set; }

    /// <summary>
    /// Shows an icon.
    /// </summary>
    /// <param name="svg">The SVG of the icon.</param>
    /// <param name="side">The side of the icon, unless the control has a size of its own.</param>
    /// <param name="color">The color of the icon.</param>
    /// <exception cref="FormatException"><paramref name="svg"/> is not a valid SVG.</exception>
    public void Show(Svg svg, double side, Primitives.Color color)
    {
        if (svg != _svg)
        {
            _drawing = SvgDrawing.Read(svg);
            _svg = svg;
            InvalidateVisual();
        }

        if (color != Color)
        {
            Color = color;
            InvalidateVisual();
        }

        if (side != _side)
        {
            _side = side;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context) => _drawing?.Draw(context, Color.ToAvalonia(), Bounds.Size);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => new(_side, _side);
}
