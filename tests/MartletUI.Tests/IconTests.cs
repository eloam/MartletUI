// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Headless.XUnit;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;
using LabelStyle = MartletUI.Primitives.LabelStyle;

namespace MartletUI.Tests;

/// <summary>
/// <c>Icon</c> draws an SVG in the color and the size of the text around it; <c>Label</c> puts a title after it.
/// </summary>
public class IconTests
{
    private const float FontSize = 20;
    private const double IconSide = 24;

    private static readonly Primitives.Color s_ink = "#D00000";

    // A shape that covers its whole area.
    private static readonly Svg s_square = new("<svg viewBox='0 0 24 24'><rect width='24' height='24'/></svg>");

    [AvaloniaFact]
    public void An_icon_takes_the_color_and_the_size_of_the_text_around_it()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Icon(s_square)).Foreground(s_ink).FontSize(FontSize)));

        IconGlyph icon = IconOf(t);
        Assert.Equal(s_ink, icon.Color);
        Assert.Equal(new Size(IconSide, IconSide), icon.Bounds.Size);
        Assert.Equal(s_ink.ToAvaloniaColor(), t.PixelAt(t.BoundsOf(icon).Center.X, t.BoundsOf(icon).Center.Y));
    }

    [AvaloniaFact]
    public void The_modifiers_of_an_icon_replace_its_color_and_its_size()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            Icon(s_square).Foreground(s_ink).FontSize(FontSize),
            Icon(s_square).Size(60, 60))));

        IconGlyph[] icons = [.. t.Controls.OfType<IconGlyph>()];
        Assert.Equal(s_ink, icons[0].Color);
        Assert.Equal(new Size(IconSide, IconSide), icons[0].Bounds.Size);
        Assert.Equal(new Size(60, 60), icons[1].Bounds.Size);
        Rect large = t.BoundsOf(icons[1]);
        Assert.Equal(Theme.Light.Palette.Text.ToAvaloniaColor(), t.PixelAt(large.Right - 2, large.Bottom - 2));
    }

    [AvaloniaFact]
    public void The_theme_gives_icons_their_size()
    {
        Theme look = Theme.Light.WithIcon(icon => icon with { Scale = 2 });
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(Icon(s_square)).FontSize(FontSize)), themes: look);

        Assert.Equal(new Size(2 * FontSize, 2 * FontSize), IconOf(t).Bounds.Size);
    }

    [AvaloniaFact]
    public void An_icon_shows_the_area_of_its_drawing_in_proportion()
    {
        // Twice as wide as high, away from the origin: centered in the square of the icon.
        var wide = new Svg("<svg viewBox='0 -960 960 480'><path d='M0-960h960v480H0z'/></svg>");
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Icon(wide).Size(80, 80).Foreground(s_ink)).Background("#FFFFFF")));

        Rect icon = t.BoundsOf(IconOf(t));
        Assert.Equal(s_ink.ToAvaloniaColor(), t.PixelAt(icon.Left + 2, icon.Center.Y));
        Assert.Equal(s_ink.ToAvaloniaColor(), t.PixelAt(icon.Right - 2, icon.Center.Y));
        Assert.NotEqual(s_ink.ToAvaloniaColor(), t.PixelAt(icon.Center.X, icon.Top + 10));
        Assert.NotEqual(s_ink.ToAvaloniaColor(), t.PixelAt(icon.Center.X, icon.Bottom - 10));
    }

    [AvaloniaFact]
    public void The_shapes_of_an_icon_that_overlap_are_filled()
    {
        var overlapping = new Svg("<svg viewBox='0 0 24 24'><path d='M0 0h16v24H0z M8 0h16v24H8z'/></svg>");
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Icon(overlapping).Size(60, 60).Foreground(s_ink))));

        Rect icon = t.BoundsOf(IconOf(t));
        Assert.Equal(s_ink.ToAvaloniaColor(), t.PixelAt(icon.Center.X, icon.Center.Y));
    }

    [AvaloniaFact]
    public void An_icon_that_changes_is_redrawn_in_the_same_control()
    {
        var right = new Svg("<svg viewBox='0 0 24 24'><path d='M12 0h12v24H12z'/></svg>");
        bool changed = false;
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Icon(changed ? right : s_square).Size(60, 60).Foreground(s_ink))));
        IconGlyph icon = IconOf(t);
        Rect bounds = t.BoundsOf(icon);
        Assert.Equal(s_ink.ToAvaloniaColor(), t.PixelAt(bounds.Left + 10, bounds.Center.Y));

        changed = true;
        t.Host.Reload();
        t.Settle();

        Assert.Same(icon, IconOf(t));
        Assert.NotEqual(s_ink.ToAvaloniaColor(), t.PixelAt(bounds.Left + 10, bounds.Center.Y));
    }

    [AvaloniaFact]
    public void An_icon_follows_the_color_and_the_size_of_the_text_around_it()
    {
        Primitives.Color color = "#0000D0";
        float size = FontSize * 2;
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Icon(s_square)).Foreground(color).FontSize(size)));
        Point inside = t.BoundsOf(IconOf(t)).TopLeft + new Point(IconSide / 2, IconSide / 2);
        Assert.Equal(color.ToAvaloniaColor(), t.PixelAt(inside.X, inside.Y));

        color = s_ink;
        t.Host.Reload();
        t.Settle();
        Assert.Equal(s_ink.ToAvaloniaColor(), t.PixelAt(inside.X, inside.Y));

        size = FontSize;
        t.Host.Reload();
        t.Settle();
        Assert.Equal(new Size(IconSide, IconSide), IconOf(t).Bounds.Size);
    }

    [AvaloniaFact]
    public void The_modifiers_of_a_label_apply_to_its_icon_and_its_title()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Label("Title", s_square).Foreground(s_ink).FontSize(FontSize))));

        Assert.Equal(s_ink, IconOf(t).Color);
        Assert.Equal(new Size(IconSide, IconSide), IconOf(t).Bounds.Size);
        Assert.Equal(s_ink.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());
        Assert.Equal(FontSize, t.TextShowing("Title").FontSize);
    }

    [AvaloniaFact]
    public void A_wrong_SVG_is_reported_and_the_rest_is_shown()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Text("a"), Observe(() => Icon(new Svg("not an SVG"))))));

        Assert.NotEmpty(t.Errors);
        Assert.True(t.HasText("a"));
    }

    [AvaloniaFact]
    public void A_label_is_an_icon_then_a_title_spaced_by_the_theme()
    {
        const float spacing = 25;
        Theme look = Theme.Light.WithIcon(icon => icon with { Spacing = spacing });
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(Label("Title", s_square)).Foreground(s_ink)), themes: look);

        Rect icon = t.BoundsOf(IconOf(t));
        Rect title = t.BoundsOf(t.TextShowing("Title"));
        Assert.Equal(icon.Right + spacing, title.Left);
        Assert.Equal(icon.Center.Y, title.Center.Y, tolerance: 1);
        Assert.Equal(s_ink, IconOf(t).Color);
    }

    [AvaloniaFact]
    public void Labels_show_the_parts_of_the_nearest_style()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(
                Label("a", s_square),
                VStack(Label("b", s_square).LabelStyle(LabelStyle.TitleOnly)),
                new LabelRow(s_square).LabelStyle(LabelStyle.TitleAndIcon))
            .LabelStyle(LabelStyle.IconOnly)));

        Assert.Equal(["b", "c"], t.Texts.Select(text => text.Text));
        Assert.Equal(2, t.Controls.OfType<IconGlyph>().Count());
    }

    [Fact]
    public void An_icon_or_a_label_without_its_parts_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Icon(null!));
        Assert.Throws<ArgumentNullException>(() => Label(null!, s_square));
        Assert.Throws<ArgumentNullException>(() => Label("a", null!));
    }

    private sealed class LabelRow(Svg icon) : Component
    {
        public override View Body => Label("c", icon);
    }

    private static IconGlyph IconOf(MartletTestHost t) => t.Controls.OfType<IconGlyph>().Single();
}
