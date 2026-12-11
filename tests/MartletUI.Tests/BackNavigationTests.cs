// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MartletUI.Menus;
using MartletUI.Tests.Probes;
using MartletUI.Widgets;
using TodoDemo.Tasks;

namespace MartletUI.Tests;

/// <summary>
/// The back keys and the back button of the mouse remove the last item of the path of the innermost visible stack.
/// </summary>
public class BackNavigationTests
{
    [AvaloniaFact]
    public void Alt_Left_goes_back()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(new Todo("first"));
        t.Settle();

        PressBack(t);

        Assert.Empty(probe.Path);
        Assert.True(Shows(t, "Home"));
    }

    [AvaloniaFact]
    public void A_back_key_that_the_focused_field_uses_stays_with_the_field()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(new Todo("first"));
        t.Settle();
        TextBox field = VisibleField(t);
        t.Click(field);
        field.CaretIndex = field.Text!.Length;

        // The field moves its caret with the arrow, Alt held or not, as Option+← moves it by a word on macOS.
        PressBack(t);

        Assert.Single(probe.Path);
        Assert.True(field.CaretIndex < field.Text.Length);
    }

    [AvaloniaFact]
    public void Cmd_bracket_goes_back_on_macOS_even_from_a_field()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(new Todo("first"));
        t.Settle();
        t.Click(VisibleField(t));

        t.Press(Key.OemOpenBrackets, PhysicalKey.BracketLeft, RawInputModifiers.Meta);

        Assert.Equal(OperatingSystem.IsMacOS() ? 0 : 1, probe.Path.Count);
    }

    [AvaloniaFact]
    public void The_back_button_of_the_mouse_goes_back_even_over_a_field()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(new Todo("first"));
        t.Settle();
        TextBox field = VisibleField(t);
        t.Click(field);

        MouseBack(t, t.BoundsOf(field).Center);

        Assert.Empty(probe.Path);
    }

    [AvaloniaFact]
    public void A_back_input_at_the_root_does_nothing()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);

        PressBack(t);
        MouseBack(t, t.BoundsOf(Stack(t)).Center);

        Assert.Empty(probe.Path);
        Assert.True(Shows(t, "Home"));
    }

    [AvaloniaFact]
    public void The_innermost_visible_stack_goes_back_first()
    {
        var probe = new NestedPathsProbe();
        using var t = new MartletTestHost(probe);
        probe.Outer.Add("s");
        probe.InnerOf("s").Add("x");
        t.Settle();

        PressBack(t);
        Assert.Equal(["s"], probe.Outer);
        Assert.Empty(probe.InnerOf("s"));

        PressBack(t);
        Assert.Empty(probe.Outer);
    }

    [AvaloniaFact]
    public void A_stack_in_a_covered_screen_does_not_go_back()
    {
        var probe = new NestedPathsProbe();
        using var t = new MartletTestHost(probe);
        probe.Outer.Add("s");
        probe.InnerOf("s").Add("x");
        probe.Outer.Add("t");
        t.Settle();

        PressBack(t);

        Assert.Equal(["s"], probe.Outer);
        Assert.Equal(["x"], probe.InnerOf("s"));
    }

    [AvaloniaFact]
    public void Of_two_stacks_side_by_side_the_one_that_holds_the_focus_goes_back()
    {
        var probe = new SideBySideStacksProbe();
        using var t = new MartletTestHost(probe);
        probe.Left.Add("a");
        probe.Right.Add("b");
        t.Settle();

        t.ButtonLabeled("right b").Focus();
        MouseBack(t, t.BoundsOf(t.ButtonLabeled("left a")).Center);
        Assert.Equal(["a"], probe.Left);
        Assert.Empty(probe.Right);

        // Without the focus in a stack that can go back, the first one goes back.
        t.ButtonLabeled("right home").Focus();
        MouseBack(t, t.BoundsOf(t.ButtonLabeled("right home")).Center);
        Assert.Empty(probe.Left);
    }

    [AvaloniaFact]
    public void Alt_Left_goes_back_below_a_drawn_menu_bar()
    {
        // The menu bar would take Alt+← to move between its menus.
        var probe = new BackMenuProbe(declaresBack: false);
        using var t = new MartletTestHost(probe);
        probe.Path.Add("a");
        t.Settle();

        PressBack(t);

        Assert.Empty(probe.Path);
        Assert.Equal(0, probe.MenuRuns);
    }

    [AvaloniaFact]
    public void Releasing_Alt_after_going_back_leaves_the_drawn_menu_bar_closed()
    {
        // Avalonia opens the bar when Alt is released alone; the stack took the ← that said it was not alone.
        var probe = new BackMenuProbe(declaresBack: false);
        using var t = new MartletTestHost(probe);
        probe.Path.Add("a");
        t.Settle();

        t.HoldingAlt(() => PressBack(t));

        Assert.Empty(probe.Path);
        Assert.False(t.Controls.OfType<MartletMenuBar>().Single().IsOpen);
        Assert.False(t.Window.FocusManager?.GetFocusedElement() is MenuItem);
    }

    [AvaloniaFact]
    public void A_menu_item_that_declares_the_back_key_keeps_it()
    {
        // The system menu bar of macOS runs the item; the drawn bar of Avalonia keeps Alt+← to move between its menus.
        var probe = new BackMenuProbe(declaresBack: true);
        using var t = new MartletTestHost(probe);
        probe.Path.Add("a");
        t.Settle();

        PressBack(t);

        Assert.Equal(["a"], probe.Path);
    }

    private static MartletNavigationStack Stack(MartletTestHost t) => t.Controls.OfType<MartletNavigationStack>().First();

    private static bool Shows(MartletTestHost t, string text) =>
        t.Texts.Any(block => block.Text == text && block.IsEffectivelyVisible);

    private static TextBox VisibleField(MartletTestHost t) =>
        t.Controls.OfType<TextBox>().Single(field => field.IsEffectivelyVisible);

    // Alt+←, the back gesture of every desktop.
    private static void PressBack(MartletTestHost t) => t.Press(Key.Left, PhysicalKey.ArrowLeft, RawInputModifiers.Alt);

    private static void MouseBack(MartletTestHost t, Point point)
    {
        t.Window.MouseDown(point, MouseButton.XButton1);
        t.Window.MouseUp(point, MouseButton.XButton1);
        t.Settle();
    }
}
