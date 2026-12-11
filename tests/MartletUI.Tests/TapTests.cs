// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Headless;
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
/// A clickable view (<c>.OnTap</c>) receives the click on its whole surface and shows the overlay of the theme on hover.
/// </summary>
public class TapTests
{
    [AvaloniaFact]
    public void A_tappable_view_runs_its_action_even_where_it_has_no_background()
    {
        int taps = 0;
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("ligne").Padding(20).OnTap(() => taps++))));
        Surface surface = Assert.IsType<Surface>(t.TextShowing("ligne").Parent);

        // In the padding, outside the text.
        t.ClickAt(t.BoundsOf(surface).TopLeft + new Vector(2, 2));

        Assert.Equal(1, taps);
    }

    [AvaloniaFact]
    public void A_tappable_view_shows_the_hover_overlay_of_the_theme()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("ligne").Padding(6).OnTap(() => { }))));
        Surface surface = Assert.IsType<Surface>(t.TextShowing("ligne").Parent);
        Assert.Equal((byte)0, surface.Background.ColorOf()?.A);

        t.Hover(surface);

        Theme light = Theme.Light;
        Assert.Equal(light.Overlay(Primitives.Color.Transparent, light.HoverOverlay).ToAvaloniaColor(), surface.Background.ColorOf());
    }

    [AvaloniaFact]
    public void The_theme_changes_the_hover_and_pressed_overlays_of_tappable_views()
    {
        const float hover = 0.2f;
        const float pressed = 0.4f;
        Theme look = Theme.Light.WithTap(tap => tap with { HoverOverlay = hover, PressedOverlay = pressed });
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(Text("ligne").Padding(6).OnTap(() => { }))), themes: look);
        Surface surface = Assert.IsType<Surface>(t.TextShowing("ligne").Parent);

        t.Hover(surface);
        Assert.Equal(
            look.Overlay(Primitives.Color.Transparent, hover).ToAvaloniaColor(), surface.Background.ColorOf());

        t.Window.MouseDown(t.BoundsOf(surface).Center, MouseButton.Left);
        t.Settle();
        Assert.Equal(
            look.Overlay(Primitives.Color.Transparent, pressed).ToAvaloniaColor(), surface.Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_tappable_view_pressed_on_its_content_shows_the_pressed_overlay_while_the_pointer_is_inside()
    {
        int taps = 0;
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(Text("ligne").Padding(20).OnTap(() => taps++))));
        Surface surface = Assert.IsType<Surface>(t.TextShowing("ligne").Parent);
        Point text = t.BoundsOf(surface).Center;
        Point padding = t.BoundsOf(surface).TopLeft + new Vector(2, 2);
        Point outside = t.BoundsOf(surface).BottomRight + new Vector(10, 10);
        Color pressed = OverlayOf(Theme.Light.PressedOverlay);

        MoveTo(text);
        t.Window.MouseDown(text, MouseButton.Left);
        t.Settle();
        Assert.Equal(pressed, surface.Background.ColorOf());

        MoveTo(outside);
        Assert.Equal(OverlayOf(0), surface.Background.ColorOf());

        MoveTo(padding);
        Assert.Equal(pressed, surface.Background.ColorOf());

        t.Window.MouseUp(padding, MouseButton.Left);
        t.Settle();
        Assert.Equal(OverlayOf(Theme.Light.HoverOverlay), surface.Background.ColorOf());
        Assert.Equal(1, taps);

        // Released outside, the press is not a click.
        t.Window.MouseDown(padding, MouseButton.Left);
        MoveTo(outside);
        t.Window.MouseUp(outside, MouseButton.Left);
        t.Settle();
        Assert.Equal(1, taps);

        void MoveTo(Point point)
        {
            t.Window.MouseMove(point);
            t.Settle();
        }

        static Color OverlayOf(float amount) =>
            Theme.Light.Overlay(Primitives.Color.Transparent, amount).ToAvaloniaColor();
    }
}
