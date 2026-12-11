// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Media;

namespace MartletUI.Rendering;

/// <summary>
/// Represents the way an element of an SVG is painted, which it hands to the elements inside it. The values of a new
/// style are those of SVG.
/// </summary>
internal sealed record SvgStyle
{
    private const string None = "none";
    private const string Transparent = "transparent";
    private const string Round = "round";

    /// <summary>
    /// Gets the transform of the element, up to the area of the SVG.
    /// </summary>
    public Matrix Transform { get; private init; } = Matrix.Identity;

    /// <summary>
    /// Gets the opacity of the element, from 0 to 1.
    /// </summary>
    public double Opacity { get; private init; } = 1;

    /// <summary>
    /// Gets a value indicating whether the inside of the shapes is painted.
    /// </summary>
    public bool IsFilled { get; private init; } = true;

    /// <summary>
    /// Gets the opacity of the inside of the shapes, from 0 to 1.
    /// </summary>
    public double FillOpacity { get; private init; } = 1;

    /// <summary>
    /// Gets the rule that tells what is inside an outline that crosses itself.
    /// </summary>
    public FillRule FillRule { get; private init; } = FillRule.NonZero;

    /// <summary>
    /// Gets a value indicating whether the outline of the shapes is painted.
    /// </summary>
    public bool IsStroked { get; private init; }

    /// <summary>
    /// Gets the opacity of the outline of the shapes, from 0 to 1.
    /// </summary>
    public double StrokeOpacity { get; private init; } = 1;

    /// <summary>
    /// Gets the width of the lines.
    /// </summary>
    public double LineWidth { get; private init; } = 1;

    /// <summary>
    /// Gets the shape of the ends of the lines.
    /// </summary>
    public PenLineCap LineCap { get; private init; } = PenLineCap.Flat;

    /// <summary>
    /// Gets the shape of the corners of the lines.
    /// </summary>
    public PenLineJoin LineJoin { get; private init; } = PenLineJoin.Miter;

    /// <summary>
    /// Gets the length from which a sharp corner is cut, relative to the width of the lines.
    /// </summary>
    public double MiterLimit { get; private init; } = 4;

    /// <summary>
    /// Gets a value indicating whether an element with the style shows something.
    /// </summary>
    public bool IsVisible => IsShown && (IsFilled || IsStroked);

    private bool IsShown { get; init; } = true;

    /// <summary>
    /// Gets the style of an element inside the element of this style.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>This style, changed by the attributes of the element.</returns>
    public SvgStyle For(SvgElement element) => this with
    {
        Transform = element.Transform * Transform,
        IsShown = IsShown && element.Text("display") != None,
        Opacity = Opacity * element.Number("opacity", 1),
        IsFilled = element.Text("fill") is { } fill ? IsPaint(fill) : IsFilled,
        FillOpacity = element.Number("fill-opacity", FillOpacity),
        FillRule = element.Text("fill-rule") is { } rule ? FillRuleOf(rule) : FillRule,
        IsStroked = element.Text("stroke") is { } stroke ? IsPaint(stroke) : IsStroked,
        StrokeOpacity = element.Number("stroke-opacity", StrokeOpacity),
        LineWidth = element.Number("stroke-width", LineWidth),
        LineCap = element.Text("stroke-linecap") is { } cap ? LineCapOf(cap) : LineCap,
        LineJoin = element.Text("stroke-linejoin") is { } join ? LineJoinOf(join) : LineJoin,
        MiterLimit = element.Number("stroke-miterlimit", MiterLimit),
    };

    // The icon is drawn in one color: a paint is any color, or a gradient.
    private static bool IsPaint(string value) => value is not (None or Transparent);

    private static FillRule FillRuleOf(string value) => value == "evenodd" ? FillRule.EvenOdd : FillRule.NonZero;

    private static PenLineCap LineCapOf(string value) => value switch
    {
        Round => PenLineCap.Round,
        "square" => PenLineCap.Square,
        _ => PenLineCap.Flat,
    };

    private static PenLineJoin LineJoinOf(string value) => value switch
    {
        Round => PenLineJoin.Round,
        "bevel" => PenLineJoin.Bevel,
        _ => PenLineJoin.Miter,
    };
}
