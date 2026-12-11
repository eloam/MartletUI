// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using MartletUI.Views;

namespace MartletUI.Rendering;

/// <summary>
/// Represents the drawing of an <see cref="Svg"/>: its shapes, in the area it shows.
/// </summary>
internal sealed class SvgDrawing
{
    private readonly Rect _area;
    private readonly List<SvgShape> _shapes = [];

    private SvgDrawing(SvgElement root)
    {
        _area = root.Area;
        Add(root, new SvgStyle());
        if (_shapes.Count == 0)
        {
            throw new FormatException("The SVG shows no shape.");
        }
    }

    /// <summary>
    /// Reads an SVG.
    /// </summary>
    /// <param name="svg">The SVG.</param>
    /// <returns>The drawing.</returns>
    /// <exception cref="FormatException"><paramref name="svg"/> is not a valid SVG, or shows nothing.</exception>
    public static SvgDrawing Read(Svg svg)
    {
        // The document type of older files is skipped: nothing is ever downloaded.
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore };
        try
        {
            using var reader = XmlReader.Create(new StringReader(svg.Source.Trim()), settings);
            return new SvgDrawing(new SvgElement(XElement.Load(reader)));
        }
        catch (XmlException exception)
        {
            throw new FormatException($"The SVG is not valid XML: {exception.Message}", exception);
        }
    }

    /// <summary>
    /// Draws the SVG in one color, as large as possible in an area, at its center.
    /// </summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="color">The color.</param>
    /// <param name="size">The size of the area.</param>
    public void Draw(DrawingContext context, Color color, Size size)
    {
        double scale = Math.Min(size.Width / _area.Width, size.Height / _area.Height);
        Matrix transform = Matrix.CreateTranslation(-_area.Center.X, -_area.Center.Y)
            * Matrix.CreateScale(scale, scale)
            * Matrix.CreateTranslation(size.Width / 2, size.Height / 2);
        using (context.PushTransform(transform))
        {
            foreach (SvgShape shape in _shapes)
            {
                shape.Draw(context, color);
            }
        }
    }

    // Adds the shapes of an element, which takes the style of the elements around it. What is only shown through a
    // reference (defs, masks, gradients) is neither a group nor a shape.
    private void Add(SvgElement element, SvgStyle inherited)
    {
        SvgStyle style = inherited.For(element);
        if (element.IsGroup)
        {
            foreach (SvgElement child in element.Children)
            {
                Add(child, style);
            }
        }
        else if (style.IsVisible && element.OutlineFor(style.FillRule) is { } outline)
        {
            _shapes.Add(new SvgShape(outline, style));
        }
    }
}
