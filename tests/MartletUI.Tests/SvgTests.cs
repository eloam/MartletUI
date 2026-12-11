// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using MartletUI.Rendering;
using MartletUI.Tests.Probes;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// An icon draws the shapes of its SVG, filled or as lines, in one color. The icons of these tests are drawn in a square
/// of 24, and the points are in its coordinates.
/// </summary>
public class SvgTests
{
    private const double Area = 24;
    private const float IconSide = 240;
    private const string Lines = "fill='none' stroke='currentColor' stroke-width='2'";

    private static readonly Primitives.Color s_ink = "#D00000";
    private static readonly Primitives.Color s_paper = "#FFFFFF";

    [AvaloniaTheory]
    [InlineData("<path d='M4 4h16v16H4z'/>", 12, 12, 2, 2)]
    [InlineData("<rect x='4' y='4' width='16' height='16'/>", 5, 5, 2, 2)]
    [InlineData("<rect x='4' y='4' width='16' height='16' rx='8'/>", 12, 12, 5, 5)]
    [InlineData("<rect x='4' y='4' width='16' height='16' ry='8'/>", 12, 12, 5, 5)]
    [InlineData("<rect x='4' y='4' width='16' height='16' rx='8' ry='1'/>", 12, 4.2, 5, 4.2)]
    [InlineData("<circle cx='12' cy='12' r='8'/>", 12, 5, 5, 5)]
    [InlineData("<ellipse cx='12' cy='12' rx='10' ry='4'/>", 3, 12, 12, 7)]
    [InlineData("<polygon points='4 4 20,4 4,20'/>", 6, 6, 18, 18)]
    [InlineData("<polyline points='4,4 20,4 4,20'/>", 6, 6, 18, 18)]
    public void A_shape_is_filled(string shape, double x, double y, double outsideX, double outsideY)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24'>{shape}</svg>");

        Assert.True(IsPainted(t, x, y));
        Assert.False(IsPainted(t, outsideX, outsideY));
    }

    [AvaloniaTheory]
    [InlineData("<path d='M4 12h16'/>", 12, 12, 12, 9)]
    [InlineData("<rect x='4' y='4' width='16' height='16'/>", 12, 4, 12, 12)]
    [InlineData("<circle cx='12' cy='12' r='8'/>", 12, 4, 12, 12)]
    [InlineData("<ellipse cx='12' cy='12' rx='10' ry='4'/>", 2, 12, 12, 12)]
    [InlineData("<line x1='4' y1='6' x2='20' y2='6'/>", 12, 6, 12, 3)]
    [InlineData("<line x1='6' y1='4' x2='6' y2='20'/>", 6, 12, 3, 12)]
    [InlineData("<polyline points='4 4 20 4 20 20'/>", 20, 12, 12, 12)]
    [InlineData("<polygon points='4 4 20 4 20 20'/>", 12, 12, 8, 14)]
    public void A_shape_is_drawn_with_lines(string shape, double x, double y, double outsideX, double outsideY)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24' {Lines}>{shape}</svg>");

        Assert.True(IsPainted(t, x, y));
        Assert.False(IsPainted(t, outsideX, outsideY));
    }

    [AvaloniaTheory]
    [InlineData("<g stroke-width='6'><g><path d='M4 12h16'/></g></g>", true)]
    [InlineData("<g stroke-width='6'><path stroke-width='2' d='M4 12h16'/></g>", false)]
    [InlineData("<path style='stroke-width: 6px; color: red' d='M4 12h16'/>", true)]
    [InlineData("<path style='stroke-width:6' stroke-width='2' d='M4 12h16'/>", true)]
    [InlineData("<path style='-x-stroke-width:6' d='M4 12h16'/>", false)]
    [InlineData("<path fill='#00F' d='M4 4h16v10H4z'/>", true)]
    [InlineData("<path fill='transparent' d='M4 4h16v16H4z'/>", false)]
    [InlineData("<g display='none'><path stroke-width='6' d='M4 12h16'/></g><path d='M4 20h16'/>", false)]
    [InlineData("<path stroke='none' stroke-width='6' d='M4 12h16'/><path d='M4 20h16'/>", false)]
    [InlineData("<path stroke-width='0' d='M4 10h16'/><path d='M4 20h16'/>", false)]
    [InlineData("<g stroke-width='0'><path stroke-width='6' d='M4 12h16'/></g>", true)]
    public void An_element_takes_the_style_of_the_elements_around_it_unless_it_has_its_own(string shapes, bool painted)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24' {Lines}>{shapes}</svg>");

        Assert.Equal(painted, IsPainted(t, 12, 10));
    }

    [AvaloniaTheory]
    [InlineData("", true)]
    [InlineData("fill-rule='nonzero'", true)]
    [InlineData("fill-rule='evenodd'", false)]
    public void The_fill_rule_tells_what_is_inside(string rule, bool painted)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24'><g {rule}><path d='M0 0h24v24H0z M8 8h8v8H8z'/></g></svg>");

        Assert.True(IsPainted(t, 4, 4));
        Assert.Equal(painted, IsPainted(t, 12, 12));
    }

    [AvaloniaTheory]
    [InlineData("", false, false)]
    [InlineData("stroke-linecap='butt'", false, false)]
    [InlineData("stroke-linecap='round'", true, false)]
    [InlineData("stroke-linecap='square'", true, true)]
    public void The_ends_of_lines_have_their_shape(string cap, bool middle, bool corner)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24' {Lines} {cap}><path stroke-width='6' d='M6 12h12'/></svg>");

        Assert.Equal(middle, IsPainted(t, 4, 12));
        Assert.Equal(corner, IsPainted(t, 3.4, 9.4));
    }

    [AvaloniaTheory]
    [InlineData("", true, true)]
    [InlineData("stroke-linejoin='miter'", true, true)]
    [InlineData("stroke-linejoin='round'", true, false)]
    [InlineData("stroke-linejoin='bevel'", false, false)]
    [InlineData("stroke-miterlimit='1'", false, false)]
    public void The_corners_of_lines_have_their_shape(string join, bool middle, bool corner)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24' {Lines} {join}><path stroke-width='6' d='M4 20V4h16'/></svg>");

        Assert.Equal(middle, IsPainted(t, 2.2, 2.2));
        Assert.Equal(corner, IsPainted(t, 1.3, 1.3));
    }

    [AvaloniaTheory]
    [InlineData("<rect width='24' height='24' fill-opacity='.5'/>")]
    [InlineData("<g opacity='.5'><rect width='24' height='24'/></g>")]
    [InlineData("<path fill='none' stroke='#000' stroke-width='24' stroke-opacity='.5' d='M0 12h24'/>")]
    [InlineData("<g opacity='.5' stroke='#000'><path fill='none' stroke-width='24' d='M0 12h24'/></g>")]
    [InlineData("<g opacity='.8'><g fill-opacity='.625'><rect width='24' height='24'/></g></g>")]
    public void A_shape_is_translucent(string shape)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24'>{shape}</svg>");

        // Half of the ink, which has no green, on the white of the paper.
        Assert.InRange(PixelOf(t, 12, 12).G, 126, 129);
    }

    [AvaloniaTheory]
    [InlineData("<rect width='4' height='4' transform='translate(10)'/>", 12, 2)]
    [InlineData("<rect width='4' height='4' transform='translate(10,12)'/>", 12, 14)]
    [InlineData("<rect x='4' y='4' width='2' height='2' transform='scale(3)'/>", 15, 15)]
    [InlineData("<rect x='4' y='4' width='2' height='4' transform='scale(3 1)'/>", 15, 6)]
    [InlineData("<rect x='12' width='4' height='4' transform='rotate(45)'/>", 8.5, 11.3)]
    [InlineData("<rect width='4' height='4' transform='rotate(90 12 12)'/>", 22, 2)]
    [InlineData("<rect y='8' width='4' height='4' transform='skewX(45)'/>", 12, 10)]
    [InlineData("<rect x='8' width='4' height='4' transform='skewY(45)'/>", 10, 12)]
    [InlineData("<rect width='4' height='4' transform='matrix(2 0 0 1 10 12)'/>", 17, 14)]
    [InlineData("<rect width='4' height='4' transform='translate(10 0) scale(2)'/>", 17, 7)]
    [InlineData("<g transform='translate(10 0)'><rect width='4' height='4' transform='scale(2)'/></g>", 17, 7)]
    public void A_transform_moves_a_shape(string shape, double x, double y)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24'>{shape}</svg>");

        Assert.True(IsPainted(t, x, y));
        Assert.False(IsPainted(t, 2, 2));
    }

    [AvaloniaTheory]
    [InlineData("<defs><rect width='24' height='24'/></defs>")]
    [InlineData("<clipPath id='a'><rect width='24' height='24'/></clipPath>")]
    [InlineData("<mask id='a'><rect width='24' height='24'/></mask>")]
    [InlineData("<title>A dot</title><text y='12'>A dot</text>")]
    [InlineData("<path/><path d=''/><polygon/><polygon points=''/><polyline points=''/>")]
    public void What_is_not_a_shape_is_ignored(string ignored)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24'>{ignored}<circle cx='12' cy='12' r='4'/></svg>");

        Assert.True(IsPainted(t, 12, 12));
        Assert.False(IsPainted(t, 4, 12));
    }

    [AvaloniaTheory]
    [InlineData("\n  <?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<svg viewBox='0 0 24 24'>{0}</svg>\n")]
    [InlineData("<!-- A dot --><svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'>{0}</svg>")]
    [InlineData("<!DOCTYPE svg PUBLIC '-//W3C//DTD SVG 1.1//EN' 'http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd'><svg viewBox='0,0,24,24'>{0}</svg>")]
    [InlineData("<svg width='24' height='24'>{0}</svg>")]
    [InlineData("<svg width='24px' height='24px'>{0}</svg>")]
    [InlineData("<svg width='1em' height='1em' viewBox='0 0 24 24'>{0}</svg>")]
    public void The_content_of_a_file_is_an_icon(string file)
    {
        using MartletTestHost t = Show(file.Replace("{0}", "<circle cx='12' cy='12' r='4'/>", StringComparison.Ordinal));

        Assert.True(IsPainted(t, 12, 12));
        Assert.True(IsPainted(t, 12, 9));
        Assert.False(IsPainted(t, 12, 7));
    }

    [AvaloniaTheory]
    [InlineData("M4e0 4h1.6e1v16h-16z")]
    [InlineData("M4 4.0005h16v16h-16-5e-4z")]
    [InlineData("M4 4h16v160E-1h-16z")]
    [InlineData("M4.0.4e1h16v16h-16z")]
    public void A_number_has_an_exponent(string path)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24'><path d='{path}'/></svg>");

        Assert.True(IsPainted(t, 5, 5));
        Assert.True(IsPainted(t, 19, 19));
        Assert.False(IsPainted(t, 3, 12));
        Assert.False(IsPainted(t, 21, 12));
    }

    [AvaloniaTheory]
    [InlineData("M2 2q0 8 4 8h6s8 0 8 8", 16, 11.7, 19.7, 11)]
    [InlineData("M2 2C2 10 2 10 6 10H12S20 10 20 18", 16, 11.7, 19.7, 11)]
    [InlineData("M2 4q0 6 4 6h4t10 10", 15, 15, 16.5, 12.5)]
    [InlineData("M2 4c0 6 0 6 4 6h4T20 20", 15, 15, 16.5, 12.5)]
    public void A_smooth_curve_only_continues_the_curve_right_before_it(
        string path, double x, double y, double outsideX, double outsideY)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24' {Lines}><path d='{path}'/></svg>");

        Assert.True(IsPainted(t, x, y));
        Assert.False(IsPainted(t, outsideX, outsideY));
    }

    [AvaloniaTheory]
    [InlineData("M4 12c0-8 8-8 8 0s8 8 8 0", 16, 18)]
    [InlineData("M4 12q4-12 8 0t8 0", 16, 18)]
    public void A_smooth_curve_continues_the_curve_before_it(string path, double x, double y)
    {
        using MartletTestHost t = Show($"<svg viewBox='0 0 24 24' {Lines}><path d='{path}'/></svg>");

        Assert.True(IsPainted(t, x, y));
        Assert.False(IsPainted(t, x, y - 4));
    }

    [AvaloniaFact]
    public void The_numbers_do_not_depend_on_the_culture()
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            using MartletTestHost t = Show(
                "<svg viewBox='0 0 24.0 24.0'><circle cx='11.5' cy='12.5' r='4.5' transform='translate(.5 -.5)'/>"
                + "<path d='M4 45e-1h16v.5h-16z'/></svg>");

            Assert.True(IsPainted(t, 12, 12));
            Assert.True(IsPainted(t, 8, 12));
            Assert.False(IsPainted(t, 7, 12));
            Assert.True(IsPainted(t, 12, 4.7));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [AvaloniaTheory]
    [InlineData("", "XML")]
    [InlineData("M4 4h16v16H4z", "XML")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='M4 4h16v16H4z'></svg>", "XML")]
    [InlineData("<path d='M4 4h16v16H4z'/>", "<path>")]
    [InlineData("<svg><path d='M4 4h16v16H4z'/></svg>", "viewBox")]
    [InlineData("<svg viewBox='0 0 24'><path d='M4 4h16v16H4z'/></svg>", "viewBox")]
    [InlineData("<svg viewBox='0 0 0 24'><path d='M4 4h16v16H4z'/></svg>", "viewBox")]
    [InlineData("<svg viewBox='0 0 24 0'><path d='M4 4h16v16H4z'/></svg>", "viewBox")]
    [InlineData("<svg viewBox='0 0 24 24'><text>a</text></svg>", "no shape")]
    [InlineData("<svg viewBox='0 0 24 24' fill='none'><path d='M4 4h16v16H4z'/></svg>", "no shape")]
    [InlineData("<svg viewBox='0 0 24 24'><circle r='50%'/></svg>", "'r'")]
    [InlineData("<svg viewBox='0 0 24 24'><g transform='turn(45)'><circle r='5'/></g></svg>", "'turn'")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='nothing'/></svg>", "'nothing'")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='M4 4h1x'/></svg>", "'M4 4h1x'")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='M4 4h'/></svg>", "'M4 4h'")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='M4'/></svg>", "'M4'")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='M4 4h.'/></svg>", "'M4 4h.'")]
    [InlineData("<svg viewBox='0 0 24 24'><path d='M4 4a1 1 0 2 0 1 1'/></svg>", "'M4 4a1 1 0 2 0 1 1'")]
    [InlineData("<svg viewBox='0 0 24 24'><polygon points='4 4 5'/></svg>", "'M4 4 5Z'")]
    public void A_wrong_SVG_throws_FormatException(string source, string message)
    {
        FormatException error = Assert.Throws<FormatException>(() => SvgDrawing.Read(new Svg(source)));

        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    private static MartletTestHost Show(string svg)
    {
        var t = new MartletTestHost(new ViewProbe(() => VStack(
            Icon(new Svg(svg)).Size(IconSide, IconSide).Foreground(s_ink)).Background(s_paper)));
        Assert.Empty(t.Errors);
        return t;
    }

    private static bool IsPainted(MartletTestHost t, double x, double y)
    {
        Color pixel = PixelOf(t, x, y);
        Assert.True(pixel == s_ink.ToAvaloniaColor() || pixel == s_paper.ToAvaloniaColor(), $"{pixel} at {x}, {y}");
        return pixel == s_ink.ToAvaloniaColor();
    }

    private static Color PixelOf(MartletTestHost t, double x, double y)
    {
        Rect icon = t.BoundsOf(t.Controls.OfType<IconGlyph>().Single());
        Assert.Equal(new Size(IconSide, IconSide), icon.Size);
        return t.PixelAt(icon.Left + x * IconSide / Area, icon.Top + y * IconSide / Area);
    }
}
