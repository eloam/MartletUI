// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MartletUI.Runtime;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Views;
using MartletUI.Widgets;
using TodoDemo.Tasks;

namespace MartletUI.Tests;

/// <summary>
/// <c>NavigationStack</c> shows the screen of the last item of its path; the screens below it are kept, hidden, and the
/// views they declare disappear until they are on top again.
/// </summary>
public class NavigationStackTests
{
    // The height of the scrolled view of the home screen, of which the probe shows 100 pixels.
    private const double ScrollOffset = 800;

    [AvaloniaFact]
    public void The_screen_on_top_is_shown_and_the_screens_below_it_are_kept_hidden()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();
        Assert.True(Shows(t, "Home 0"));

        probe.Path.Add(new TaskItem("a"));
        t.Settle();
        Assert.True(Shows(t, "a: open"));
        Assert.False(Shows(t, "Home 0"));
        Assert.True(t.HasText("Home 0"));

        probe.Path.Add(new TaskItem("b"));
        t.Settle();
        Assert.True(Shows(t, "b: open"));
        Assert.False(Shows(t, "a: open"));

        probe.Path.RemoveAt(1);
        t.Settle();
        Assert.True(Shows(t, "a: open"));
        Assert.False(t.HasText("b: open"));
    }

    [AvaloniaFact]
    public void A_stack_draws_its_screens_and_nothing_else()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);
        AssertScreenFillsStack();

        probe.Path.Add(new Todo("first"));
        t.Settle();

        AssertScreenFillsStack();

        void AssertScreenFillsStack()
        {
            MartletNavigationStack stack = t.Controls.OfType<MartletNavigationStack>().Single();
            Assert.All(stack.Children, child => Assert.IsType<ScreenHost>(child));
            Assert.Equal(t.BoundsOf(stack), t.BoundsOf(stack.Children.Single(child => child.IsVisible)));
        }
    }

    [AvaloniaFact]
    public void Pushing_and_popping_read_the_path_without_computing_the_view_that_declares_the_stack()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();
        int runs = probe.BodyRuns;

        probe.Path.Add(new TaskItem("a"));
        t.Settle();
        probe.Path.Clear();
        t.Settle();

        Assert.True(Shows(t, "Home 0"));
        Assert.Equal(runs, probe.BodyRuns);
    }

    [AvaloniaFact]
    public void A_screen_drawn_by_a_view_follows_the_state_of_its_item()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        var task = new TaskItem("a");
        probe.Path.Add(task);
        t.Settle();
        int runs = probe.BodyRuns;

        task.Done = true;
        t.Settle();

        Assert.True(Shows(t, "a: done"));
        Assert.Equal(runs, probe.BodyRuns);
    }

    [AvaloniaFact]
    public void A_covered_screen_disappears_and_appears_again_when_it_is_on_top()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();

        probe.Path.Add(new TaskItem("a"));
        t.Settle();
        probe.Path.Clear();
        t.Settle();

        Assert.Equal("appear home, disappear home, appear a, disappear a, appear home", probe.Log.ToString());
    }

    [AvaloniaTheory]
    [InlineData("docs", "docs/readme.md")]
    [InlineData("a", "a.b")]
    [InlineData("a", "a~b")]
    public void A_screen_whose_item_starts_like_the_one_below_it_is_not_covered(string below, string above)
    {
        List<string> log = [];
        var path = new StateList<string>();
        using var t = new MartletTestHost(new ViewProbe(() => Views.Ui.NavigationStack(
            path,
            Views.Ui.Text("Home"),
            item => Views.Ui.Text(item).OnAppear(() => log.Add(item)).OnDisappear(() => log.Add($"not {item}")))));

        path.Add(below);
        t.Settle();
        path.Add(above);
        t.Settle();

        Assert.Equal([below, $"not {below}", above], log);
    }

    [AvaloniaFact]
    public void A_view_added_to_a_covered_screen_appears_when_the_screen_is_on_top()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(new TaskItem("a"));
        t.Settle();

        probe.ShowExtra = true;
        t.Settle();
        Assert.True(t.HasText("Extra"));
        Assert.DoesNotContain("appear extra", probe.Log.Lines);

        probe.Path.Clear();
        t.Settle();
        Assert.Contains("appear extra", probe.Log.Lines);
    }

    [AvaloniaFact]
    public void A_covered_screen_follows_its_state_and_keeps_its_controls_and_scroll_position()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();
        ScrollViewer scroller = t.Controls.OfType<ScrollViewer>().Single();
        scroller.Offset = new Vector(0, ScrollOffset);
        t.Settle();
        Button open = t.ButtonLabeled("Open");

        probe.Path.Add(new TaskItem("a"));
        t.Settle();
        probe.Counter++;
        t.Settle();
        Assert.True(t.HasText("Home 1"));
        Assert.False(Shows(t, "Home 1"));

        probe.Path.Clear();
        t.Settle();
        Assert.True(Shows(t, "Home 1"));
        Assert.Same(scroller, t.Controls.OfType<ScrollViewer>().Single());
        Assert.Equal(ScrollOffset, scroller.Offset.Y);
        Assert.Same(open, t.ButtonLabeled("Open"));
    }

    [AvaloniaFact]
    public void The_focus_goes_back_to_the_control_that_had_it_when_its_screen_is_on_top_again()
    {
        var probe = new ViewDestinationProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();
        Button open = t.ButtonLabeled("Open");
        open.Focus();

        t.ClickButton("Open");
        Assert.True(Shows(t, "opened: open"));
        Assert.NotSame(open, t.Window.FocusManager?.GetFocusedElement());

        probe.Path.Clear();
        t.Settle();
        Assert.Same(open, t.Window.FocusManager?.GetFocusedElement());
    }

    [AvaloniaFact]
    public void A_screen_that_is_a_component_is_created_once_and_keeps_its_state_while_covered()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        t.Settle();
        VisibleField(t).Focus();
        t.Type("abc");
        Assert.True(Shows(t, "Draft 1: abc"));

        // The view that declares the stack is computed again, then another screen covers the first one.
        probe.Counter++;
        t.Settle();
        probe.Path.Add(2);
        t.Settle();
        Assert.True(Shows(t, "Editor 2"));
        probe.Path.RemoveAt(1);
        t.Settle();

        Assert.True(Shows(t, "Draft 1: abc"));
        Assert.Equal([1, 2], probe.Created.Select(screen => screen.Id));
        Assert.Null(probe.Created[1].Host);
    }

    [AvaloniaFact]
    public void A_popped_screen_is_created_again_when_its_item_is_pushed_again()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        t.Settle();
        probe.Created[0].Draft = "abc";
        t.Settle();

        probe.Path.Clear();
        t.Settle();
        probe.Path.Add(1);
        t.Settle();

        Assert.Equal(2, probe.Created.Count);
        Assert.True(Shows(t, "Draft 1: "));
    }

    [AvaloniaFact]
    public void A_state_read_while_a_screen_is_created_neither_creates_it_again_nor_updates_the_window()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        t.Settle();
        UpdateStats before = t.Stats;

        probe.Prefix = "x";
        t.Settle();

        Assert.Single(probe.Created);
        Assert.True(Shows(t, "Editor 1"));
        Assert.Equal(before, t.Stats);
    }

    [AvaloniaFact]
    public void An_update_beside_the_stack_checks_its_path_once()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        probe.Path.Add(2);
        t.Settle();

        probe.Sibling.Count++;
        t.Settle();

        // The counter beside the stack is computed; the scope of the path is kept as it is, with its screens.
        Assert.Equal(new UpdateStats(Evaluated: 1, Reused: 1, Scopes: 7), t.Stats);
    }

    [AvaloniaFact]
    public void Hot_reload_computes_the_screens_again_without_creating_them_again()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        probe.Path.Add(2);
        t.Settle();
        probe.Created[0].Draft = "abc";
        t.Settle();

        HotReload.UpdateApplication(null);
        t.Settle();
        Assert.Equal(new UpdateStats(Evaluated: 5, Reused: 0, Scopes: 7), t.Stats);
        Assert.Equal(2, probe.Created.Count);
        Assert.Equal("abc", probe.Created[0].Draft);

        probe.Sibling.Count++;
        t.Settle();
        Assert.Equal(new UpdateStats(Evaluated: 1, Reused: 1, Scopes: 7), t.Stats);
    }

    [AvaloniaFact]
    public void Removing_an_entry_below_the_top_keeps_the_screen_on_top()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        foreach (int id in (int[])[1, 2, 3])
        {
            probe.Path.Add(id);
            t.Settle();
        }

        probe.Created[2].Draft = "abc";
        t.Settle();
        TextBox field = VisibleField(t);

        probe.Path.RemoveAt(0);
        t.Settle();

        Assert.Same(field, VisibleField(t));
        Assert.True(Shows(t, "Draft 3: abc"));
        Assert.Equal(3, probe.Created.Count);
        Assert.Null(probe.Created[0].Host);
        Assert.Single(probe.Log.Lines, line => line == "disappear 1");
    }

    [AvaloniaFact]
    public void The_task_of_a_covered_screen_is_cancelled_and_starts_again_when_the_screen_is_on_top()
    {
        var probe = new ComponentDestinationProbe();
        using var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        t.Settle();
        probe.Path.Add(2);
        t.Settle();
        probe.Path.RemoveAt(1);
        t.Settle();
        probe.Path.Clear();
        t.Settle();

        Assert.Equal(
            "appear 1, task 1, cancel 1, disappear 1, appear 2, task 2, cancel 2, disappear 2, " +
            "appear 1, task 1, cancel 1, disappear 1",
            probe.Log.ToString());
    }

    [AvaloniaFact]
    public void Closing_the_window_does_not_make_a_covered_screen_disappear_twice()
    {
        var probe = new ComponentDestinationProbe();
        var t = new MartletTestHost(probe);
        probe.Path.Add(1);
        t.Settle();
        probe.Path.Add(2);
        t.Settle();

        t.Dispose();

        Assert.Single(probe.Log.Lines, line => line == "disappear 1");
        Assert.Single(probe.Log.Lines, line => line == "disappear 2");
    }

    [AvaloniaFact]
    public void The_rows_of_a_list_in_a_covered_screen_disappear_and_appear_again()
    {
        var probe = new CoveredListProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();
        Assert.Equal(["appear a", "appear b", "appear c"], probe.Log.Lines.Order());
        probe.Log.Clear();

        probe.Path.Add(1);
        t.Settle();
        Assert.Equal(["disappear a", "disappear b", "disappear c"], probe.Log.Lines.Order());
        probe.Log.Clear();

        probe.Path.Clear();
        t.Settle();
        Assert.Equal(["appear a", "appear b", "appear c"], probe.Log.Lines.Order());
    }

    [AvaloniaFact]
    public void A_stack_in_a_covered_screen_shows_its_screens_when_that_screen_is_on_top()
    {
        var probe = new NestedStackProbe();
        using var t = new MartletTestHost(probe);
        t.Settle();

        probe.Outer.Add("s");
        t.Settle();
        Assert.Equal("appear home, disappear home, appear s root", probe.Log.ToString());
        probe.Log.Clear();

        probe.Outer.Add("t");
        t.Settle();
        Assert.Equal("disappear s root, appear t root", probe.Log.ToString());
        probe.Log.Clear();

        // Both inner stacks read the same path: the one in the covered screen gains a screen that does not appear.
        probe.Inner.Add("1");
        t.Settle();
        Assert.Equal("disappear t root, appear t 1", probe.Log.ToString());
        probe.Log.Clear();

        probe.Outer.RemoveAt(1);
        t.Settle();
        Assert.Equal("disappear t 1, appear s 1", probe.Log.ToString());
        Assert.True(Shows(t, "s 1"));
    }

    [AvaloniaFact]
    public void A_stack_that_leaves_the_tree_forgets_its_covered_screens()
    {
        var probe = new NestedStackProbe();
        using var t = new MartletTestHost(probe);
        probe.Outer.Add("s");
        probe.Inner.Add("1");
        t.Settle();
        probe.Outer.Clear();
        probe.Inner.Clear();
        t.Settle();
        probe.Log.Clear();

        // The same screen, at the same place, with a stack whose root is not covered any more.
        probe.Outer.Add("s");
        t.Settle();

        Assert.Equal("disappear home, appear s root", probe.Log.ToString());
    }

    private static bool Shows(MartletTestHost t, string text) =>
        t.Texts.Any(block => block.Text == text && block.IsEffectivelyVisible);

    private static TextBox VisibleField(MartletTestHost t) =>
        t.Controls.OfType<TextBox>().Single(field => field.IsEffectivelyVisible);
}
