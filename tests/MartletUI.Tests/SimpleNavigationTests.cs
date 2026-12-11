// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MartletUI.Runtime;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// A stack that keeps its path, destinations by type, <c>NavigationLink</c> and <c>Navigation</c>: an action pushes and
/// goes back on the stack above its control, without a path passed by hand.
/// </summary>
/// <remarks>
/// With one stack on screen, an action that lost its stack would still find it, as an action declared outside any stack
/// does: the tests that check which stack an action acts on show two stacks.
/// </remarks>
public class SimpleNavigationTests
{
    [AvaloniaFact]
    public void A_link_pushes_the_screen_of_its_value_and_the_screen_goes_back_by_itself()
    {
        var probe = new SimpleStackProbe(NavigationLink("Open", new Route.Item("a")));
        using var t = new MartletTestHost(probe);

        t.ClickButton("Open");
        Assert.True(Shows(t, "Item a"));

        t.ClickButton("Close item");
        Assert.True(t.ButtonLabeled("Open").IsEffectivelyVisible);
        Assert.False(t.HasText("Item a"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_link_in_a_component_computed_again_alone_pushes_on_its_stack()
    {
        var home = new CountingHome();
        var probe = new SimpleStackProbe(home);
        using var t = new MartletTestHost(probe);
        int bodyRuns = probe.BodyRuns;

        home.Count = 1;
        t.Settle();
        t.ClickButton("Open 1");

        Assert.Equal(bodyRuns, probe.BodyRuns);
        Assert.True(Shows(t, "Item a"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_link_in_a_row_of_a_list_pushes_on_its_stack()
    {
        string[] names = ["a", "b", "c"];
        var probe = new SimpleStackProbe(List(names, name => NavigationLink($"Row {name}", new Route.Item(name))));
        using var t = new MartletTestHost(probe);

        t.ClickButton("Row b");

        Assert.True(Shows(t, "Item b"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void Links_of_nested_stacks_push_on_the_nearest_one()
    {
        var probe = new SimpleStackProbe(
            VStack(NavigationLink("Outer", new Route.Project("p")), Inner()),
            stack => stack.Destination<Route.Project>(project => Text($"Outer {project.Name}")));
        using var t = new MartletTestHost(probe, height: 600);

        t.ClickButton("Inner");
        Assert.True(Shows(t, "Inner i"));
        Assert.True(t.ButtonLabeled("Outer").IsEffectivelyVisible);

        t.ClickButton("Outer");
        Assert.True(Shows(t, "Outer p"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_tap_a_check_box_and_the_submit_of_a_field_push_on_their_stack()
    {
        var probe = new SimpleStackProbe(VStack(
            Text("Tap me").NavigationLink(new Route.Item("tap")),
            Checkbox(false, _ => Navigation.Push(new Route.Item("check")), "Check"),
            TextField("", _ => { }, onSubmit: () => Navigation.Push(new Route.Item("submit"))),
            Inner()));
        using var t = new MartletTestHost(probe, height: 600);

        t.Click(t.TextShowing("Tap me"));
        Assert.True(Shows(t, "Item tap"));
        t.ClickButton("Close item");

        t.Click(t.CheckBoxLabeled("Check"));
        Assert.True(Shows(t, "Item check"));
        t.ClickButton("Close item");

        t.Click(t.Controls.OfType<TextBox>().First());
        t.Press(Key.Enter, PhysicalKey.Enter);
        Assert.True(Shows(t, "Item submit"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_menu_item_declared_outside_any_stack_acts_on_the_innermost_visible_stack()
    {
        var probe = new SimpleStackProbe(VStack(NavigationLink("Open", new Route.Item("a")), Inner()));
        var app = new ViewProbe(() => VStack(
            MenuBar(Menu("&Go", MenuItem("&Home", () => Navigation.BackToRoot()).Shortcut("Ctrl+H"))),
            probe));
        using var t = new MartletTestHost(app, height: 600);
        t.ClickButton("Inner");
        Assert.True(Shows(t, "Inner i"));

        t.Press(Key.H, PhysicalKey.H, MartletTestHost.Command);

        Assert.True(t.ButtonLabeled("Inner").IsEffectivelyVisible);
        Assert.False(t.HasText("Inner i"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_menu_item_declared_outside_any_stack_acts_on_the_stack_that_holds_the_focus()
    {
        static NavigationStackView Side(string name) =>
            NavigationStack(VStack(Text($"{name} home"), TextField("", _ => { })))
                .Destination<Route.Item>(item => Text($"{name} {item.Name}"));
        var app = new ViewProbe(() => VStack(
            MenuBar(Menu("&Go", MenuItem("&Push", () => Navigation.Push(new Route.Item("x"))).Shortcut("Ctrl+P"))),
            HStack(Side("Left").Grow(), Side("Right").Grow())));
        using var t = new MartletTestHost(app, width: 800);

        t.Click(t.Controls.OfType<TextBox>().ElementAt(1));
        t.Press(Key.P, PhysicalKey.P, MartletTestHost.Command);

        Assert.True(Shows(t, "Right x"));
        Assert.False(t.HasText("Left x"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void An_action_without_any_stack_reports_an_InvalidOperationException()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Button("Back", () => Navigation.Back())));

        t.ClickButton("Back");

        Assert.Contains("no navigation stack", Assert.IsType<InvalidOperationException>(Assert.Single(t.Errors)).Message);
    }

    [AvaloniaFact]
    public void Navigation_in_a_view_being_computed_throws_an_InvalidOperationException()
    {
        using var t = new MartletTestHost(new SimpleStackProbe(new ViewProbe(() =>
        {
            Navigation.Back();
            return Text("Home");
        })));

        Assert.Contains("outside an action", Assert.IsType<InvalidOperationException>(Assert.Single(t.Errors)).Message);
    }

    [AvaloniaFact]
    public void An_async_action_goes_back_after_an_await()
    {
        var probe = new SimpleStackProbe(
            NavigationLink("Open", new Route.Project("p")),
            stack => stack.Destination<Route.Project>(_ => Button("Save", async () =>
            {
                await Task.Yield();
                await Task.Delay(20);
                Navigation.Back();
            })));
        using var t = new MartletTestHost(probe);
        t.ClickButton("Open");

        t.ClickButton("Save");
        t.WaitUntil(() => !t.HasButton("Save"));

        Assert.True(t.ButtonLabeled("Open").IsEffectivelyVisible);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_task_of_a_screen_goes_back_after_an_await()
    {
        var probe = new SimpleStackProbe(
            NavigationLink("Open", new Route.Project("p")),
            stack => stack.Destination<Route.Project>(_ => Text("Loading").Task(async cancellation =>
            {
                await Task.Delay(20, cancellation);
                Navigation.Back();
            })));
        using var t = new MartletTestHost(probe);
        t.ClickButton("Open");
        Assert.True(Shows(t, "Loading"));

        t.WaitUntil(() => !t.HasText("Loading"));

        Assert.True(t.ButtonLabeled("Open").IsEffectivelyVisible);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_task_of_a_screen_pushes_on_its_stack_while_an_inner_stack_is_visible()
    {
        var probe = new SimpleStackProbe(
            VStack(
                Text("Outer home").Task(async cancellation =>
                {
                    await Task.Delay(20, cancellation);
                    Navigation.Push(new Route.Project("auto"));
                }),
                Inner()),
            stack => stack.Destination<Route.Project>(project => Text($"Outer {project.Name}")));
        using var t = new MartletTestHost(probe, height: 600);

        t.WaitUntil(() => t.HasText("Outer auto") || t.Errors.Count > 0);

        Assert.True(Shows(t, "Outer auto"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_view_computed_after_an_await_runs_outside_the_action()
    {
        var task = new TaskItem("a");
        Exception? error = null;
        var app = new ViewProbe(() =>
        {
            if (task.Done)
            {
                error = Record.Exception(() => Navigation.Current);
            }

            return Button("Finish", async () =>
            {
                await Task.Delay(10);
                task.Done = true;
            });
        });
        var probe = new SimpleStackProbe(app);
        using var t = new MartletTestHost(probe);

        t.ClickButton("Finish");
        t.WaitUntil(() => error is not null);

        Assert.IsType<InvalidOperationException>(error);
    }

    [AvaloniaFact]
    public void The_path_that_a_stack_keeps_survives_the_updates_of_its_parent_and_a_hot_reload()
    {
        var probe = new SimpleStackProbe(NavigationLink("Edit", "x"));
        using var t = new MartletTestHost(probe);
        t.ClickButton("Edit");
        t.Click(VisibleField(t));
        t.Type("draft");
        Assert.True(Shows(t, "Draft x: draft"));

        probe.Counter = 5;
        t.Settle();
        Assert.True(Shows(t, "Draft x: draft"));

        HotReload.UpdateApplication(null);
        t.Settle();
        Assert.True(Shows(t, "Draft x: draft"));
        Assert.Equal(1, probe.DraftsCreated);

        t.ClickButton("Close draft");
        Assert.True(t.ButtonLabeled("Edit").IsEffectivelyVisible);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_stack_removed_by_a_condition_and_shown_again_starts_from_its_root()
    {
        var probe = new SimpleStackProbe(NavigationLink("Open", new Route.Item("a")));
        using var t = new MartletTestHost(probe);
        t.ClickButton("Open");

        probe.ShowsStack = false;
        t.Settle();
        probe.ShowsStack = true;
        t.Settle();

        Assert.True(t.ButtonLabeled("Open").IsEffectivelyVisible);
        Assert.False(t.HasText("Item a"));
    }

    [AvaloniaFact]
    public void An_entry_is_drawn_by_the_destination_of_its_type_else_of_its_nearest_base_type_else_of_an_interface()
    {
        var probe = new SimpleStackProbe(
            VStack(
                NavigationLink("Item", new Route.Item("a")),
                NavigationLink("Project", new Route.Project("p")),
                NavigationLink("Report", new Route.Report("r")),
                NavigationLink("Settings", new SettingsPage("s"))),
            stack => stack
                .Destination<Route>(route => Text($"Route {route.GetType().Name}"))
                .Destination<Route.Area>(area => Text($"Area {area.GetType().Name}"))
                .Destination<IPage>(page => Text($"Page {page.Name}")));
        using var t = new MartletTestHost(probe, height: 600);

        (string Link, string Screen)[] expected =
            [("Item", "Item a"), ("Project", "Route Project"), ("Report", "Area Report"), ("Settings", "Page s")];
        foreach ((string link, string screen) in expected)
        {
            t.ClickButton(link);
            Assert.True(Shows(t, screen), screen);
            t.Press(Key.Left, PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        }

        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_later_destination_of_the_same_type_replaces_the_earlier_one()
    {
        var probe = new SimpleStackProbe(
            NavigationLink("Open", new Route.Item("a")),
            stack => stack.Destination<Route.Item>(item => Text($"Replaced {item.Name}")));
        using var t = new MartletTestHost(probe);

        t.ClickButton("Open");

        Assert.True(Shows(t, "Replaced a"));
        Assert.False(t.HasText("Item a"));
    }

    [AvaloniaFact]
    public void An_entry_without_a_destination_shows_an_error_in_place_of_its_screen()
    {
        var probe = new SimpleStackProbe(NavigationLink("Open", 42));
        using var t = new MartletTestHost(probe, showErrors: true);

        t.ClickButton("Open");

        Assert.Contains(t.Texts, text => text.IsEffectivelyVisible && text.Text!.Contains(".Destination<Int32>", StringComparison.Ordinal));
        Assert.IsType<InvalidOperationException>(Assert.Single(t.Errors));
        t.Press(Key.Left, PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        Assert.True(t.ButtonLabeled("Open").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void A_link_and_Navigation_write_the_path_of_the_application()
    {
        var path = new StateList<Route.Item>();
        using var t = new MartletTestHost(new ViewProbe(() =>
            NavigationStack(path, NavigationLink("Open", new Route.Item("a")))
                .Destination<Route.Item>(item => Button($"Item {item.Name}", () => Navigation.Push(new Route.Item("b"))))));

        t.ClickButton("Open");
        t.ClickButton("Item a");

        Assert.Equal([new Route.Item("a"), new Route.Item("b")], path);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_path_of_the_application_rejects_a_value_of_another_type()
    {
        var path = new StateList<Route.Item>();
        using var t = new MartletTestHost(new ViewProbe(() =>
            NavigationStack(path, NavigationLink("Open", 42)).Destination<Route.Item>(item => Text(item.Name))));

        t.ClickButton("Open");

        Assert.IsType<ArgumentException>(Assert.Single(t.Errors));
        Assert.Empty(path);
    }

    [AvaloniaFact]
    public void Going_back_at_the_root_does_nothing_and_back_to_the_root_removes_every_screen()
    {
        var path = new StateList<string>(["a", "b"]);
        using var t = new MartletTestHost(new ViewProbe(() =>
            NavigationStack(path, Button("Back at the root", () => Navigation.Back()))
                .Destination<string>(name => Button($"Root from {name}", () => Navigation.BackToRoot()))));

        t.ClickButton("Root from b");
        Assert.Empty(path);

        t.ClickButton("Back at the root");
        Assert.Empty(path);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_back_button_goes_back_on_the_stack_of_its_screen()
    {
        // The button of the outer screen shows above an inner stack that could go back too.
        using var t = new MartletTestHost(new ViewProbe(Outer), height: 600);
        t.ClickButton("Open project");
        t.ClickButton("Open item");

        t.ClickButton("‹ Items");
        Assert.True(t.ButtonLabeled("Open item").IsEffectivelyVisible);
        Assert.True(t.ButtonLabeled("‹ Projects").IsEffectivelyVisible);

        t.ClickButton("Open item");
        t.ClickButton("‹ Projects");
        Assert.True(t.ButtonLabeled("Open project").IsEffectivelyVisible);
        Assert.Empty(t.Errors);

        static View Outer() =>
            NavigationStack(NavigationLink("Open project", new Route.Project("p")))
                .Destination<Route.Project>(_ => VStack(Toolbar(Button("‹ Projects", Navigation.Back)), Items()));

        static View Items() =>
            NavigationStack(NavigationLink("Open item", new Route.Item("i")))
                .Destination<Route.Item>(_ => VStack(Toolbar(Button("‹ Items", Navigation.Back))));
    }

    [Fact]
    public void A_link_or_a_push_of_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => NavigationLink("Open", null!));
        Assert.Throws<ArgumentNullException>(() => Text("Open").NavigationLink(null!));
        Assert.Throws<ArgumentNullException>(() => NavigationStack(Text("Home")).Destination((Func<string, View>)null!));
    }

    // A stack nested in a screen, at its root, which pushes its own items.
    private static NavigationStackView Inner() =>
        NavigationStack(NavigationLink("Inner", new Route.Item("i")))
            .Destination<Route.Item>(item => Text($"Inner {item.Name}"));

    private static bool Shows(MartletTestHost t, string text) =>
        t.Texts.Any(block => block.Text == text && block.IsEffectivelyVisible);

    private static TextBox VisibleField(MartletTestHost t) =>
        t.Controls.OfType<TextBox>().Single(field => field.IsEffectivelyVisible);
}
