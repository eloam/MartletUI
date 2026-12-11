// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// A control reached with the keyboard shows a ring around it, in the look of its theme (<see cref="FocusTheme"/>),
/// which takes no space; a click shows none.
/// </summary>
public class FocusRingTests
{
    // The middle of the ring of the standard theme, outside the control: the gap, then half of the thickness.
    private const double RingCenter = 3;

    private static readonly Color s_page = Theme.Light.Palette.Page.ToAvaloniaColor();
    private static readonly Color s_accent = Theme.Light.Palette.Accent.ToAvaloniaColor();

    [AvaloniaFact]
    public void Tab_shows_a_ring_around_a_button_without_moving_it()
    {
        using MartletTestHost t = Show(() => Button("OK"));
        Rect before = t.BoundsOf(t.ButtonLabeled("OK"));
        Assert.All(AroundOf(before), point => Assert.Equal(s_page, t.PixelAt(point.X, point.Y)));

        Tab(t);

        Assert.Equal(before, t.BoundsOf(t.ButtonLabeled("OK")));
        Assert.All(AroundOf(before), point => Assert.Equal(s_accent, t.PixelAt(point.X, point.Y)));

        // The gap between the button and the ring.
        Assert.Equal(s_page, t.PixelAt(before.Center.X, before.Y - 1));
    }

    [AvaloniaFact]
    public void Tab_shows_a_ring_around_a_checkbox()
    {
        using MartletTestHost t = Show(() => Checkbox(false, onChange: null, label: "Case"));
        Rect box = t.BoundsOf(t.CheckBoxLabeled("Case"));

        Tab(t);

        Assert.All(AroundOf(box), point => Assert.Equal(s_accent, t.PixelAt(point.X, point.Y)));
    }

    [AvaloniaFact]
    public void Tab_shows_a_ring_around_a_button_with_a_template()
    {
        using MartletTestHost t = Show(() => Button("OK").Template(_ => Box().Size(80, 40)));
        Rect button = t.BoundsOf(t.ButtonLabeled("OK"));

        Tab(t);

        Assert.All(AroundOf(button), point => Assert.Equal(s_accent, t.PixelAt(point.X, point.Y)));
    }

    [AvaloniaFact]
    public void A_click_shows_no_ring()
    {
        using MartletTestHost t = Show(() => Button("OK"));
        Rect button = t.BoundsOf(t.ButtonLabeled("OK"));

        t.ClickButton("OK");

        Assert.True(t.ButtonLabeled("OK").IsFocused);
        Assert.All(AroundOf(button), point => Assert.Equal(s_page, t.PixelAt(point.X, point.Y)));
    }

    [AvaloniaFact]
    public void The_ring_goes_to_the_next_control()
    {
        using MartletTestHost t = Show(() => VStack(Button("a"), Button("b")).Spacing(20));

        Tab(t);
        Tab(t);

        Assert.All(
            AroundOf(t.BoundsOf(t.ButtonLabeled("a"))), point => Assert.Equal(s_page, t.PixelAt(point.X, point.Y)));
        Assert.All(
            AroundOf(t.BoundsOf(t.ButtonLabeled("b"))), point => Assert.Equal(s_accent, t.PixelAt(point.X, point.Y)));
    }

    [AvaloniaFact]
    public void A_text_field_shows_its_focus_with_its_border_only()
    {
        using MartletTestHost t = Show(() => TextField("texte", onChange: null));

        Tab(t);

        Assert.True(t.Field.IsFocused);
        Assert.Empty(t.Controls.OfType<FocusRing>());
    }

    [AvaloniaFact]
    public void The_theme_gives_the_ring_its_look()
    {
        Primitives.Color color = "#D00000";
        Theme look = Theme.Light
            .WithFocus(focus => focus with { Color = color, Thickness = 4, Gap = 1 })
            .WithButton(button => button with { Radius = 9 });
        using MartletTestHost t = Show(() => Button("OK"), look);

        Tab(t);

        FocusRing ring = t.Controls.OfType<FocusRing>().Single();
        Assert.Equal(color.ToAvaloniaColor(), ring.BorderBrush.ColorOf());
        Assert.Equal(new Thickness(4), ring.BorderThickness);
        Assert.Equal(new CornerRadius(9 + 1 + 4), ring.CornerRadius);
        Assert.Equal(t.BoundsOf(t.ButtonLabeled("OK")).Inflate(1 + 4), t.BoundsOf(ring));
    }

    [AvaloniaFact]
    public void The_ring_follows_the_radius_of_the_button_and_the_color_scheme()
    {
        using MartletTestHost t = Show(() => Button("OK").Radius(15));
        Tab(t);
        FocusRing ring = t.Controls.OfType<FocusRing>().Single();
        Assert.Equal(new CornerRadius(15 + Theme.Light.Focus.Gap + Theme.Light.Focus.Thickness), ring.CornerRadius);

        t.Host.Themes.SystemScheme = ColorScheme.Dark;
        t.Settle();

        Assert.Equal(
            Theme.Dark[Theme.Dark.Focus.Color].ToAvaloniaColor(),
            t.Controls.OfType<FocusRing>().Single().BorderBrush.ColorOf());
    }

    [AvaloniaFact]
    public void The_ring_of_a_scrolled_button_stays_inside_the_scroll_view()
    {
        using MartletTestHost t = Show(() => VStack(
            Box().Height(50),
            ScrollView(VStack(Button("OK"), Box().Height(500))).Height(100)));
        Tab(t);
        ScrollViewer scroll = t.Controls.OfType<ScrollViewer>().Single();
        Rect button = t.BoundsOf(t.ButtonLabeled("OK"));

        scroll.Offset = new Vector(0, button.Height / 2);
        t.Settle();

        // The top of the ring is above the scroll view: only its bottom is shown.
        Rect scrolled = t.BoundsOf(t.ButtonLabeled("OK"));
        Assert.Equal(s_page, t.PixelAt(scrolled.Center.X, scrolled.Top - RingCenter));
        Assert.Equal(s_accent, t.PixelAt(scrolled.Center.X, scrolled.Bottom + RingCenter));
    }

    // A window with the view in the middle of a page, away from its edges.
    private static MartletTestHost Show(Func<View> view, Theme? theme = null) =>
        new(new ViewProbe(() => VStack(view()).Padding(40)), themes: theme is null ? null : (Themes)theme);

    private static void Tab(MartletTestHost t) => t.Press(Key.Tab, PhysicalKey.Tab);

    // A point on each side of the ring.
    private static Point[] AroundOf(Rect control) =>
    [
        new(control.Center.X, control.Top - RingCenter),
        new(control.Center.X, control.Bottom + RingCenter),
        new(control.Left - RingCenter, control.Center.Y),
        new(control.Right + RingCenter, control.Center.Y),
    ];
}
