// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MartletUI.Menus;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Widgets;
using TodoDemo.Tasks;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// The bar of <c>NavigationStack</c> shows the title of the screen on top and a back button; the back button, the back
/// keys and the back button of the mouse remove the last item of the path of the innermost visible stack.
/// </summary>
public class NavigationBarTests
{
    // The standard bar: its height and its separator.
    private const double StandardBarHeight = 45;

    // The bounds of controls are compared to the pixel.
    private const int Pixels = 0;

    [AvaloniaFact]
    public void A_root_without_a_title_shows_no_bar()
    {
        var probe = new TitledStackProbe { RootTitle = null };
        using var t = new MartletTestHost(probe);

        Assert.Null(Bar(t));
        Assert.False(t.HasText("Tasks"));
    }

    [AvaloniaFact]
    public void A_root_with_a_title_shows_it_in_a_bar_without_a_back_button()
    {
        using var t = new MartletTestHost(new TitledStackProbe());

        Assert.NotNull(Bar(t));
        Assert.True(Shows(t, "Tasks"));
        Assert.DoesNotContain(t.Controls.OfType<Button>(), button => button.Content is string label && label.StartsWith('‹'));
    }

    [AvaloniaFact]
    public void A_pushed_screen_shows_its_title_and_a_back_button_labeled_with_the_title_below()
    {
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe);

        t.ClickButton("Open");

        Assert.True(Shows(t, "first"));
        Assert.True(t.HasButton("‹ Tasks"));
        Assert.False(Shows(t, "Tasks"));
    }

    [AvaloniaFact]
    public void The_back_button_says_Back_when_the_screen_below_has_no_title()
    {
        var probe = new TitledStackProbe { RootTitle = null };
        using var t = new MartletTestHost(probe);

        probe.Path.Add(new Todo("first"));
        t.Settle();

        Assert.True(t.HasButton("‹ Back"));
    }

    [AvaloniaFact]
    public void The_back_button_removes_the_last_item_of_the_path()
    {
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.AddRange([new Todo("first"), new Todo("second")]);
        t.Settle();

        t.ClickButton("‹ first");
        Assert.Single(probe.Path);
        Assert.True(Shows(t, "Detail first"));

        t.ClickButton("‹ Tasks");
        Assert.Empty(probe.Path);
        Assert.True(Shows(t, "Home"));
        Assert.False(t.HasButton("‹ Tasks"));
    }

    [AvaloniaFact]
    public void The_bar_follows_the_titles_of_the_screen_on_top_and_of_the_screen_below()
    {
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe);
        var first = new Todo("first");
        var second = new Todo("second");
        probe.Path.AddRange([first, second]);
        t.Settle();

        // The screen below is covered: it follows its state all the same.
        first.Title = "renamed";
        second.Title = "other";
        t.Settle();
        Assert.True(t.HasButton("‹ renamed"));
        Assert.True(Shows(t, "other"));

        probe.RootTitle = "Inbox";
        probe.Path.Clear();
        t.Settle();
        Assert.True(Shows(t, "Inbox"));
    }

    [AvaloniaFact]
    public void Screens_made_of_components_are_named_by_their_modifier_or_by_the_view_that_their_Body_returns()
    {
        var probe = new TitledComponentProbe();
        using var t = new MartletTestHost(probe);
        Assert.True(Shows(t, "Start"));

        probe.Path.Add(1);
        t.Settle();
        Assert.True(Shows(t, "Screen 1"));
        Assert.True(t.HasButton("‹ Start"));

        probe.Created.Single().Name = "Renamed";
        t.Settle();
        Assert.True(Shows(t, "Renamed"));
    }

    [AvaloniaFact]
    public void The_bar_is_drawn_above_the_screen_on_top_which_fills_the_rest_of_the_stack()
    {
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe);

        probe.Path.Add(new Todo("first"));
        t.Settle();

        Rect bar = t.BoundsOf(Bar(t)!);
        Rect screen = t.BoundsOf(t.Controls.OfType<ScreenHost>().Single(host => host.IsVisible));
        Rect stack = t.BoundsOf(Stack(t));
        Assert.Equal(StandardBarHeight, bar.Height, Pixels);
        Assert.Equal(stack.Top, bar.Top, Pixels);
        Assert.Equal(bar.Bottom, screen.Top, Pixels);
        Assert.Equal(stack.Bottom, screen.Bottom, Pixels);
        Assert.Equal(stack.Width, screen.Width, Pixels);
    }

    [AvaloniaFact]
    public void The_theme_sets_the_label_of_the_back_button_and_the_height_of_the_bar()
    {
        const float height = 60;
        Theme theme = Theme.Light.WithNavigationBar(bar => bar with
        {
            BackLabel = "Return",
            BackGlyph = "",
            Height = height,
            SeparatorWidth = 0,
        });
        var probe = new TitledStackProbe { RootTitle = null };
        using var t = new MartletTestHost(probe, themes: theme);

        probe.Path.Add(new Todo("first"));
        t.Settle();

        Assert.True(t.HasButton("Return"));
        Assert.Equal(height, t.BoundsOf(Bar(t)!).Height, Pixels);
    }

    [AvaloniaFact]
    public void A_template_of_the_theme_draws_the_bar()
    {
        Theme theme = Theme.Light.WithNavigationBar(bar => bar with
        {
            Template = state => HStack(
                Text($"[{state.Title}]"),
                state.CanGoBack ? Button($"Up to {state.BackTitle}", state.Back) : null),
        });
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe, themes: theme);

        probe.Path.Add(new Todo("first"));
        t.Settle();
        Assert.True(Shows(t, "[first]"));

        t.ClickButton("Up to Tasks");
        Assert.Empty(probe.Path);
        Assert.True(Shows(t, "[Tasks]"));
        Assert.False(t.HasButton("Up to Tasks"));
    }

    [AvaloniaFact]
    public void The_back_action_of_a_template_does_nothing_at_the_root()
    {
        Theme theme = Theme.Light.WithNavigationBar(bar => bar with { Template = state => Button("Up", state.Back) });
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe, themes: theme);

        t.ClickButton("Up");

        Assert.Empty(probe.Path);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_title_keeps_its_control_when_the_back_button_appears()
    {
        var probe = new TitledStackProbe();
        using var t = new MartletTestHost(probe);
        TextBlock title = t.TextShowing("Tasks");

        probe.Path.Add(new Todo("first"));
        t.Settle();

        Assert.Same(title, t.TextShowing("first"));
    }

    [AvaloniaFact]
    public void Alt_Left_goes_back()
    {
        var probe = new TitledStackProbe();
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
        var probe = new TitledStackProbe();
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
        var probe = new TitledStackProbe();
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
        var probe = new TitledStackProbe();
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
        var probe = new TitledStackProbe();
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

    // The bar is the child of the stack that is not the container of a screen.
    private static Control? Bar(MartletTestHost t) => Stack(t).Children.SingleOrDefault(child => child is not ScreenHost);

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
