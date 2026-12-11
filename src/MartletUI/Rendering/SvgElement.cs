// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace MartletUI.Rendering;

/// <summary>
/// Reads an element of an SVG: a group or a shape.
/// </summary>
/// <param name="element">The element, in the XML of the SVG.</param>
internal sealed partial class SvgElement(XElement element)
{
    private const string Root = "svg";
    private const string Pixels = "px";

    // The text found, in the text that replaces it.
    private const string WholeMatch = "$0";

    /// <summary>
    /// Gets a value indicating whether the element only holds other elements.
    /// </summary>
    public bool IsGroup => Name is Root or "g";

    /// <summary>
    /// Gets the elements inside the element.
    /// </summary>
    public IEnumerable<SvgElement> Children => element.Elements().Select(child => new SvgElement(child));

    /// <summary>
    /// Gets the area that the SVG shows, when the element is its root.
    /// </summary>
    /// <exception cref="FormatException">The element is not the root of an SVG, or its area is empty.</exception>
    public Rect Area
    {
        get
        {
            if (Name != Root)
            {
                throw new FormatException($"An SVG starts with <{Root}>, not with <{Name}>.");
            }

            double[] area = Text("viewBox") is { } viewBox
                ? NumbersIn(viewBox)
                : [0, 0, Number("width"), Number("height")];
            return area is [double x, double y, > 0 and double width, > 0 and double height]
                ? new Rect(x, y, width, height)
                : throw new FormatException("The SVG needs a viewBox of four numbers, such as \"0 0 24 24\".");
        }
    }

    /// <summary>
    /// Gets the transform of the element in the element around it.
    /// </summary>
    public Matrix Transform
    {
        get
        {
            Matrix transform = Matrix.Identity;
            foreach (Match function in FunctionPattern().Matches(Text("transform") ?? ""))
            {
                // The last function applies first.
                transform = TransformOf(function.Groups["name"].Value, NumbersIn(function.Groups["values"].Value))
                    * transform;
            }

            return transform;
        }
    }

    private string Name => element.Name.LocalName;

    /// <summary>
    /// Gets the outline of the shape.
    /// </summary>
    /// <param name="rule">The rule that tells what is inside an outline that crosses itself.</param>
    /// <returns>The outline, or <see langword="null"/> when the element is not a shape.</returns>
    /// <exception cref="FormatException">The outline is not valid.</exception>
    public Geometry? OutlineFor(FillRule rule) => Name switch
    {
        "path" => PathOf(Text("d"), rule),
        "polygon" when Text("points") is { Length: > 0 } points => PathOf($"M{points}Z", rule),
        "polyline" when Text("points") is { Length: > 0 } points => PathOf($"M{points}", rule),
        "line" => new LineGeometry(
            new Point(Number("x1"), Number("y1")),
            new Point(Number("x2"), Number("y2"))),
        "circle" => EllipseOf(Number("r"), Number("r")),
        "ellipse" => EllipseOf(Number("rx"), Number("ry")),
        "rect" => RectangleOf(),
        _ => null,
    };

    /// <summary>
    /// Gets the value of an attribute, or of a property of the <c>style</c> attribute, which comes first.
    /// </summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>The value, or <see langword="null"/> when the element has none.</returns>
    public string? Text(string name)
    {
        string? declared = element.Attribute("style")?.Value
            .Split(';')
            .Select(declaration => declaration.Split(':', 2, StringSplitOptions.TrimEntries))
            .LastOrDefault(declaration => declaration.Length == 2 && declaration[0] == name)?[1];
        return declared ?? element.Attribute(name)?.Value.Trim();
    }

    /// <summary>
    /// Gets the number in an attribute.
    /// </summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="fallback">The number when the element does not have the attribute.</param>
    /// <returns>The number.</returns>
    /// <exception cref="FormatException">The attribute is not a number.</exception>
    public double Number(string name, double fallback = 0)
    {
        if (Text(name) is not { } text)
        {
            return fallback;
        }

        string digits = text.EndsWith(Pixels, StringComparison.Ordinal) ? text[..^Pixels.Length] : text;
        return double.TryParse(digits, CultureInfo.InvariantCulture, out double number)
            ? number
            : throw new FormatException($"The attribute '{name}' of an SVG must be a number, not '{text}'.");
    }

    private static Matrix TransformOf(string function, double[] values) => (function, values) switch
    {
        ("translate", [double x]) => Matrix.CreateTranslation(x, 0),
        ("translate", [double x, double y]) => Matrix.CreateTranslation(x, y),
        ("scale", [double both]) => Matrix.CreateScale(both, both),
        ("scale", [double x, double y]) => Matrix.CreateScale(x, y),
        ("rotate", [double angle]) => Matrix.CreateRotation(Matrix.ToRadians(angle)),
        ("rotate", [double angle, double x, double y]) => Matrix.CreateTranslation(-x, -y)
            * Matrix.CreateRotation(Matrix.ToRadians(angle))
            * Matrix.CreateTranslation(x, y),
        ("skewX", [double angle]) => Matrix.CreateSkew(Matrix.ToRadians(angle), 0),
        ("skewY", [double angle]) => Matrix.CreateSkew(0, Matrix.ToRadians(angle)),
        ("matrix", [double a, double b, double c, double d, double e, double f]) => new Matrix(a, b, c, d, e, f),
        _ => throw new FormatException($"An SVG has no transform '{function}' with {values.Length} numbers."),
    };

    private static double[] NumbersIn(string text) => [.. NumberPattern().Matches(text).Select(ValueOf)];

    private static double ValueOf(Match number) => double.Parse(number.ValueSpan, CultureInfo.InvariantCulture);

    // An outline in the syntax of SVG paths. Avalonia does not read the numbers with an exponent (5e-4), and a smooth
    // curve after a line goes on from an earlier curve: an empty curve between them makes it start from the line.
    private static Geometry? PathOf(string? path, FillRule rule)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        string digits = NumberPattern().Replace(path, number => number.ValueSpan.ContainsAny('e', 'E')
            ? string.Create(CultureInfo.InvariantCulture, $" {ValueOf(number):0.######}")
            : number.Value);
        string curves = SmoothCubicPattern().Replace(digits, $"c0 0 0 0 0 0{WholeMatch}");
        curves = SmoothQuadraticPattern().Replace(curves, $"q0 0 0 0{WholeMatch}");
        try
        {
            return Geometry.Parse((rule == FillRule.EvenOdd ? "F0 " : "F1 ") + curves);
        }
        catch (InvalidDataException exception)
        {
            throw new FormatException($"The outline '{path}' of an SVG is not valid: {exception.Message}", exception);
        }
    }

    private EllipseGeometry EllipseOf(double radiusX, double radiusY) => new()
    {
        Center = new Point(Number("cx"), Number("cy")),
        RadiusX = radiusX,
        RadiusY = radiusY,
    };

    // A rectangle whose corners have one radius takes it in both directions.
    private RectangleGeometry RectangleOf()
    {
        double radiusX = Number("rx", Number("ry"));
        double radiusY = Number("ry", Number("rx"));
        return new RectangleGeometry(
            new Rect(Number("x"), Number("y"), Number("width"), Number("height")), radiusX, radiusY);
    }

    [GeneratedRegex(@"(?<name>\w+)\s*\((?<values>[^)]*)\)")]
    private static partial Regex FunctionPattern();

    [GeneratedRegex(@"[-+]?(\d+\.?\d*|\.\d+)([eE][-+]?\d+)?")]
    private static partial Regex NumberPattern();

    // A smooth cubic curve, then a smooth quadratic one, that does not follow a curve of its kind.
    [GeneratedRegex("(?<=[mlhvqtaz][^a-z]*)s", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SmoothCubicPattern();

    [GeneratedRegex("(?<=[mlhvcsaz][^a-z]*)t", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SmoothQuadraticPattern();
}
