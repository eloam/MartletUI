// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using MartletUI.Hosting;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// Interface zoom: declared by the root view (<c>.Zoom(Bind.Zoom)</c>), bounded, applied to the layout, driven by
/// Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS), which write the bound state.
/// </summary>
public class ZoomTests
{
    [AvaloniaFact]
    public void Shortcuts_zoom_a_window_without_zoom_modifier_in_steps_within_bounds()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Text("x")));

        PressZoomIn(t);
        t.Press(Key.OemPlus, PhysicalKey.Equal, MartletTestHost.Command);
        Assert.Equal(1.2, t.Host.Zoom);

        for (int i = 0; i < 40; i++)
            PressZoomOut(t);
        Assert.Equal(WindowZoom.Min, t.Host.Zoom);

        PressActualSize(t);
        Assert.Equal(WindowZoom.ActualSize, t.Host.Zoom);
    }

    [AvaloniaFact]
    public void Shortcuts_write_the_bound_state_in_steps_within_bounds()
    {
        var probe = new ZoomProbe();
        using var t = new MartletTestHost(probe);

        PressZoomIn(t);
        PressZoomIn(t);
        Assert.Equal(1.2, probe.Zoom);
        Assert.Equal(1.2, t.Host.Zoom);

        for (int i = 0; i < 40; i++)
            PressZoomIn(t);
        Assert.Equal(WindowZoom.Max, probe.Zoom);

        PressActualSize(t);
        Assert.Equal(WindowZoom.ActualSize, probe.Zoom);
        Assert.Equal(WindowZoom.ActualSize, t.Host.Zoom);
    }

    [AvaloniaFact]
    public void Setting_the_state_zooms_the_window_without_evaluating_the_root_view_again()
    {
        var probe = new ZoomProbe();
        using var t = new MartletTestHost(probe);
        Color accent = Theme.Light.Palette.Accent.ToAvaloniaColor();
        Assert.NotEqual(accent, t.PixelAt(150, 60));

        probe.Zoom = 2;
        t.Settle();

        // The 100 × 40 box now covers 200 × 80, and the root view only passes the binding: it is not computed again.
        Assert.Equal(2, t.Host.Zoom);
        Assert.Equal(accent, t.PixelAt(150, 60));
        Assert.Equal(0, t.Stats.Evaluated);
    }

    [AvaloniaFact]
    public void A_bound_zoom_applies_before_the_first_frame()
    {
        var probe = new ZoomProbe { Zoom = 1.5 };
        using var t = new MartletTestHost(probe);

        Assert.Equal(1.5, t.Host.Zoom);
    }

    [AvaloniaFact]
    public void A_value_out_of_bounds_zooms_to_the_bound_and_is_written_back_to_the_state()
    {
        var probe = new ZoomProbe();
        using var t = new MartletTestHost(probe);

        probe.Zoom = 10;
        t.Settle();
        Assert.Equal(WindowZoom.Max, t.Host.Zoom);
        Assert.Equal(WindowZoom.Max, probe.Zoom);

        probe.Zoom = 0.1;
        t.Settle();
        Assert.Equal(WindowZoom.Min, t.Host.Zoom);
        Assert.Equal(WindowZoom.Min, probe.Zoom);

        probe.Zoom = double.NaN;
        t.Settle();
        Assert.Equal(WindowZoom.ActualSize, t.Host.Zoom);
        Assert.Equal(WindowZoom.ActualSize, probe.Zoom);
    }

    [AvaloniaFact]
    public void A_view_that_shows_the_zoom_shows_the_bound_it_was_written_back_to()
    {
        var probe = new ZoomLabelProbe();
        using var t = new MartletTestHost(probe);

        t.ClickButton("+1");
        t.ClickButton("+1");
        Assert.True(t.HasText("3"));

        // 4 is out of bounds: the state goes back to 3, and so does the text, in the update of the click itself (no queued
        // job runs before the check).
        t.ButtonLabeled("+1").RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

        Assert.Equal(WindowZoom.Max, probe.Zoom);
        Assert.True(t.HasText("3"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_setter_that_refuses_the_bound_is_written_once_per_value_read()
    {
        int writes = 0;
        var zoom = new Binding<double>(() => 5, _ => writes++);
        using var t = new MartletTestHost(new ViewProbe(() => Text("x").Zoom(zoom)));

        t.Host.Reload();
        t.Settle();

        Assert.Equal(WindowZoom.Max, t.Host.Zoom);
        Assert.Equal(1, writes);
    }

    [AvaloniaFact]
    public void A_fixed_zoom_ignores_the_shortcuts()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Text("x").Zoom(1.5)));
        Assert.Equal(1.5, t.Host.Zoom);

        PressZoomIn(t);
        PressActualSize(t);

        Assert.Equal(1.5, t.Host.Zoom);
    }

    [AvaloniaFact]
    public void A_fixed_zoom_is_clamped()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Text("x").Zoom(10)));

        Assert.Equal(WindowZoom.Max, t.Host.Zoom);
    }

    [AvaloniaFact]
    public void The_zoom_of_a_component_that_the_root_returns_zooms_the_window()
    {
        var probe = new ZoomedComponentProbe();
        using var t = new MartletTestHost(probe);

        PressZoomIn(t);
        t.ClickButton("+");

        Assert.Equal(1.1, probe.Zoom);
        Assert.Equal(1.1, t.Host.Zoom);
        Assert.True(t.HasText("1"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_zoom_of_a_group_at_the_root_zooms_the_window_once()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Group(Text("a"), Text("b")).Zoom(1.5)));

        Assert.Equal(1.5, t.Host.Zoom);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_zoom_of_another_view_is_reported_once_and_ignored()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("a").Zoom(2), Text("b"))));

        t.Host.Reload();
        t.Settle();

        Assert.Equal(WindowZoom.ActualSize, t.Host.Zoom);
        InvalidOperationException error = Assert.IsType<InvalidOperationException>(Assert.Single(t.Errors));
        Assert.Contains("'.Zoom'", error.Message);
        Assert.Contains("'TextView'", error.Message);
    }

    [AvaloniaFact]
    public void A_menu_item_takes_over_the_zoom_shortcut_that_it_declares()
    {
        var probe = new ZoomProbe();
        using var t = new MartletTestHost(probe);

        // Ctrl+= is the item's, with its own step; Ctrl and the + of the keypad stay the window's.
        t.Press(Key.OemPlus, PhysicalKey.Equal, MartletTestHost.Command);
        Assert.Equal(1 + ZoomProbe.MenuStep, probe.Zoom);

        PressZoomIn(t);
        Assert.Equal(1.6, probe.Zoom);
    }

    [AvaloniaFact]
    public void Zoom_shortcuts_can_be_disabled()
    {
        var probe = new ZoomProbe();
        using var t = new MartletTestHost(probe);
        t.Host.ZoomShortcuts = false;

        PressZoomIn(t);
        PressZoomOut(t);

        Assert.Equal(WindowZoom.ActualSize, probe.Zoom);
        Assert.Equal(WindowZoom.ActualSize, t.Host.Zoom);
    }

    private static void PressZoomIn(MartletTestHost t) => t.Press(Key.Add, PhysicalKey.NumPadAdd, MartletTestHost.Command);

    private static void PressZoomOut(MartletTestHost t) => t.Press(Key.OemMinus, PhysicalKey.Minus, MartletTestHost.Command);

    private static void PressActualSize(MartletTestHost t) => t.Press(Key.D0, PhysicalKey.Digit0, MartletTestHost.Command);
}
