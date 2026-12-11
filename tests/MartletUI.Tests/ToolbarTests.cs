// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MartletUI.Panels;
using MartletUI.Primitives;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;
using Color = MartletUI.Primitives.Color;
using Rect = Avalonia.Rect;

namespace MartletUI.Tests;

/// <summary>
/// <c>Toolbar</c> is a row of views with an optional title in its center, whose look the modifiers replace.
/// </summary>
public class ToolbarTests
{
    private const double WindowWidth = 400;
    private const double DefaultHeight = 44;
    private const double DefaultInset = 8;

    // The bounds of controls are compared to the pixel.
    private const int Pixels = 0;

    private static readonly Color s_fill = "#FFE08A";
    private static readonly Color s_line = "#D00000";

    [AvaloniaFact]
    public void A_toolbar_fills_the_width_and_a_spacer_sends_the_next_views_to_the_right()
    {
        using MartletTestHost t = Show(Toolbar(Button("Back"), Spacer(), Button("Delete")));

        Rect bar = t.BoundsOf(BarOf(t));
        Rect back = t.BoundsOf(t.ButtonLabeled("Back"));
        Rect delete = t.BoundsOf(t.ButtonLabeled("Delete"));
        Assert.Equal(new Rect(0, 0, WindowWidth, DefaultHeight), bar);
        Assert.Equal(DefaultInset, back.Left, Pixels);
        Assert.Equal(WindowWidth - DefaultInset, delete.Right, Pixels);
        Assert.Equal(DefaultHeight / 2, back.Center.Y, Pixels);
        Assert.Equal(DefaultHeight, t.BoundsOf(t.TextShowing("Below")).Top, Pixels);
        Assert.Equal(Theme.Light.Palette.Surface.ToAvaloniaColor(), BarOf(t).Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_toolbar_fills_the_width_without_a_spacer_or_a_title()
    {
        using MartletTestHost t = Show(Toolbar(Button("Back")));

        Assert.Equal(WindowWidth, t.BoundsOf(BarOf(t)).Width, Pixels);
    }

    [AvaloniaFact]
    public void A_title_is_centered_in_the_bar_between_views_of_different_widths()
    {
        using MartletTestHost t = Show(
            Toolbar(Box().Size(120, 20), Spacer(), Box().Size(20, 20)).Title("Title"));

        Rect title = t.BoundsOf(t.TextShowing("Title"));
        Assert.Equal(WindowWidth / 2, title.Center.X, Pixels);
        Assert.Equal(DefaultHeight / 2, title.Center.Y, Pixels);
    }

    [AvaloniaFact]
    public void A_title_without_a_spacer_is_centered_too()
    {
        using MartletTestHost t = Show(Toolbar(Button("Back")).Title("Title"));

        Assert.Equal(WindowWidth / 2, t.BoundsOf(t.TextShowing("Title")).Center.X, Pixels);
        Assert.Equal(DefaultInset, t.BoundsOf(t.ButtonLabeled("Back")).Left, Pixels);
    }

    [AvaloniaFact]
    public void A_title_that_would_cover_a_view_stays_beside_it()
    {
        const float leftWidth = 220;
        using MartletTestHost t = Show(
            Toolbar(Box().Size(leftWidth, 20), Spacer(), Box().Size(20, 20)).Title("Title"));

        Rect title = t.BoundsOf(t.TextShowing("Title"));
        Assert.True(leftWidth > (WindowWidth - title.Width) / 2, "The left view must reach the place of the title.");
        Assert.Equal(DefaultInset + leftWidth + Theme.Light.Spacing, title.Left, Pixels);
    }

    [AvaloniaFact]
    public void A_title_too_long_is_cut_short_between_the_views_of_the_bar()
    {
        const string longTitle = "A title that is much too long to fit between the two buttons of the bar";
        using MartletTestHost t = Show(Toolbar(Button("Back"), Spacer(), Button("Delete")).Title(longTitle));

        Rect back = t.BoundsOf(t.ButtonLabeled("Back"));
        Rect delete = t.BoundsOf(t.ButtonLabeled("Delete"));
        Rect title = t.BoundsOf(t.TextShowing(longTitle));
        Assert.Equal(WindowWidth - DefaultInset, delete.Right, Pixels);
        Assert.InRange(title.Left, back.Right, delete.Left);
        Assert.InRange(title.Right, back.Right, delete.Left);
        Assert.True(t.TextShowing(longTitle).TextLayout.TextLines[0].HasCollapsed);
    }

    [AvaloniaFact]
    public void A_view_that_grows_keeps_its_share_of_the_space_beside_a_title()
    {
        // Layers, as the place of the title, which is centered instead of filling its share.
        using MartletTestHost t = Show(Toolbar(ZStack(Button("a")).Grow(), Button("b")).Title("Title"));

        double natural = t.BoundsOf(t.ButtonLabeled("b")).Width;
        Assert.True(t.BoundsOf(t.Controls.OfType<LayerStack>().First()).Width > 2 * natural);
    }

    [AvaloniaFact]
    public void A_title_can_be_any_view()
    {
        using MartletTestHost t = Show(Toolbar(Button("Back")).Title(Text("Title").Foreground(s_line)));

        Assert.Equal(s_line.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());
        Assert.Equal(WindowWidth / 2, t.BoundsOf(t.TextShowing("Title")).Center.X, Pixels);
    }

    [AvaloniaFact]
    public void The_views_of_the_bar_keep_their_controls_when_a_title_appears()
    {
        bool titled = false;
        var probe = new ViewProbe(() => titled ? Bar().Title("Title") : Bar());
        using var t = new MartletTestHost(probe, WindowWidth);
        Button back = t.ButtonLabeled("Back");
        Button delete = t.ButtonLabeled("Delete");

        titled = true;
        t.Host.Reload();
        t.Settle();

        Assert.True(t.HasText("Title"));
        Assert.Same(back, t.ButtonLabeled("Back"));
        Assert.Same(delete, t.ButtonLabeled("Delete"));

        // The overlay is a ZStack, as the title is in the bar: each keeps a place of its own.
        static ToolbarView Bar() => Toolbar(Button("Back"), Spacer(), Button("Delete").Overlay(Text("1")));
    }

    [AvaloniaFact]
    public void The_views_of_a_block_are_those_of_the_bar()
    {
        bool deletes = true;
        using MartletTestHost t = Show(Toolbar(() =>
        {
            Button("Back");
            Spacer();
            if (deletes)
                Button("Delete");
        }));

        Assert.Equal(DefaultInset, t.BoundsOf(t.ButtonLabeled("Back")).Left, Pixels);
        Assert.Equal(WindowWidth - DefaultInset, t.BoundsOf(t.ButtonLabeled("Delete")).Right, Pixels);
    }

    [AvaloniaFact]
    public void The_modifiers_replace_the_look_of_the_bar()
    {
        const float height = 80;
        const float inset = 20;
        const float line = 3;
        const float radius = 12;
        using MartletTestHost t = Show(Toolbar(Button("Back"), Spacer(), Button("Delete"))
            .Title("Title")
            .Background(s_fill)
            .Border(s_line, line)
            .Radius(radius)
            .Height(height)
            .Padding(inset, 0)
            .Foreground(s_line));

        Surface bar = BarOf(t);
        Assert.Equal(s_fill.ToAvaloniaColor(), bar.Background.ColorOf());
        Assert.Equal(s_line.ToAvaloniaColor(), bar.BorderBrush.ColorOf());
        Assert.Equal(new Avalonia.Thickness(line), bar.BorderThickness);
        Assert.Equal(new CornerRadius(radius), bar.CornerRadius);
        Assert.Equal(s_line.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());

        Rect back = t.BoundsOf(t.ButtonLabeled("Back"));
        Assert.Equal(height, t.BoundsOf(bar).Height, Pixels);
        Assert.Equal(inset + line, back.Left, Pixels);
        Assert.Equal(height / 2, back.Center.Y, Pixels);
        Assert.Equal(height / 2, t.BoundsOf(t.TextShowing("Title")).Center.Y, Pixels);
        Assert.Equal(WindowWidth / 2, t.BoundsOf(t.TextShowing("Title")).Center.X, Pixels);
    }

    [AvaloniaFact]
    public void The_spacing_and_the_alignment_of_the_bar_are_those_of_a_row()
    {
        const float spacing = 30;
        using MartletTestHost t = Show(Toolbar(Button("a"), Button("b")).Spacing(spacing).Alignment(Align.End));

        Rect first = t.BoundsOf(t.ButtonLabeled("a"));
        Assert.Equal(spacing, t.BoundsOf(t.ButtonLabeled("b")).Left - first.Right, Pixels);
        Assert.Equal(DefaultHeight, first.Bottom, Pixels);
    }

    [AvaloniaFact]
    public void The_spacing_of_the_bar_is_that_of_the_theme_unless_set()
    {
        const float spacing = 25;
        using var t = new MartletTestHost(
            new ViewProbe(() => Toolbar(Button("a"), Button("b"))), themes: Theme.Light.WithSpacing(spacing));

        Assert.Equal(
            spacing, t.BoundsOf(t.ButtonLabeled("b")).Left - t.BoundsOf(t.ButtonLabeled("a")).Right, Pixels);
    }

    [AvaloniaFact]
    public void A_bar_grows_with_a_view_taller_than_it_unless_its_height_is_set()
    {
        const float tall = 90;
        const float set = 30;
        using MartletTestHost grown = Show(Toolbar(Box().Size(20, tall)));
        using MartletTestHost fixedHeight = Show(Toolbar(Box().Size(20, 10)).Height(set));

        Assert.Equal(tall, grown.BoundsOf(BarOf(grown)).Height, Pixels);
        Assert.Equal(set, fixedHeight.BoundsOf(BarOf(fixedHeight)).Height, Pixels);
    }

    [Fact]
    public void A_null_title_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Toolbar().Title((string)null!));
        Assert.Throws<ArgumentNullException>(() => Toolbar().Title((View)null!));
    }

    // A window with the bar at its top and a text below.
    private static MartletTestHost Show(ToolbarView bar) =>
        new(new ViewProbe(() => VStack(bar, Text("Below")).Spacing(0)), WindowWidth);

    // The surface that draws the look of the bar, around its row.
    private static Surface BarOf(MartletTestHost t) =>
        (Surface)t.Controls.OfType<FlexStack>().Single(stack => stack.Axis == Axis.Horizontal).Parent!;
}
