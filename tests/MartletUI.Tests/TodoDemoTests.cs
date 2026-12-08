// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MartletUI.Menus;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Widgets;
using TodoDemo.App;
using TodoDemo.Design;
using TodoDemo.Settings;
using TodoDemo.Tasks;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// User scenarios on the sample application, rendered by the Avalonia engine.
/// </summary>
public class TodoDemoTests
{
    // The zoom steps by 0.1 in the View menu, which adds up rounding: 1.2000000000000002.
    private const int ZoomPrecision = 10;

    private static MartletTestHost Demo() => new(new TodoApp(new AppSettings(), new TaskStore()), 560, 720, DemoThemes.Create());

    [AvaloniaFact]
    public void Counter_increments_decrements_and_resets()
    {
        using MartletTestHost t = Demo();

        t.ClickButton("+");
        t.ClickButton("+");
        t.ClickButton("−");
        Assert.True(t.HasText("1"));
        Assert.True(t.HasButton("Reset"));

        t.ClickButton("Reset");
        Assert.True(t.HasText("0"));
        Assert.False(t.HasButton("Reset"));
    }

    [AvaloniaFact]
    public void Typing_then_Enter_adds_a_task_and_clears_the_field()
    {
        using MartletTestHost t = Demo();
        t.Click(t.Field);

        t.Type("Publish the release");
        t.Press(Key.Enter, PhysicalKey.Enter);

        Assert.True(t.HasText("Publish the release"));
        Assert.Equal("", t.Field.Text);
        Assert.True(t.HasText("2 left"));
    }

    [AvaloniaFact]
    public void Backspace_and_arrows_edit_at_the_caret()
    {
        using MartletTestHost t = Demo();
        t.Click(t.Field);

        t.Type("abd");
        t.Press(Key.Left, PhysicalKey.ArrowLeft);
        t.Type("c");
        t.Press(Key.End, PhysicalKey.End);
        t.Press(Key.Back, PhysicalKey.Backspace);

        Assert.Equal("abc", t.Field.Text);
    }

    [AvaloniaFact]
    public void Tapping_a_row_toggles_the_task()
    {
        using MartletTestHost t = Demo();

        t.Click(t.TextShowing("Add a mobile backend"));
        Assert.True(t.HasText("0 left"));
        Assert.All(t.Controls.OfType<MartletCheckBox>(), box => Assert.True(box.IsChecked));

        t.Click(t.TextShowing("Add a mobile backend"));
        Assert.True(t.HasText("1 left"));
    }

    [AvaloniaFact]
    public void A_task_opens_in_a_screen_of_its_own_whose_edits_the_list_shows_when_the_user_goes_back()
    {
        var app = new TodoApp(new AppSettings(), new TaskStore());
        using var t = new MartletTestHost(app, 560, 720, DemoThemes.Create());

        // The last row is the task that is not done.
        t.Click(t.Controls.OfType<Button>().Last(button => Equals(button.Content, "›")));
        Assert.Equal("Add a mobile backend", Assert.Single(app.Path).Title);
        Assert.True(t.HasButton("‹ Back"));
        TextBox title = t.Controls.OfType<TextBox>().Single(field => field.IsEffectivelyVisible);
        Assert.Equal("Add a mobile backend", title.Text);

        t.Click(title);
        title.CaretIndex = title.Text!.Length;
        t.Type(" today");
        Assert.Contains(t.Texts, block => block.Text == "Add a mobile backend today" && block.IsEffectivelyVisible);

        t.ClickButton("‹ Back");
        Assert.Empty(app.Path);
        Assert.False(t.HasButton("‹ Back"));
        Assert.True(t.TextShowing("Add a mobile backend today").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Deleting_the_open_task_goes_back_to_the_list_without_it()
    {
        var app = new TodoApp(new AppSettings(), new TaskStore());
        using var t = new MartletTestHost(app, 560, 720, DemoThemes.Create());
        t.Click(t.Controls.OfType<Button>().Last(button => Equals(button.Content, "›")));

        t.ClickButton("Delete");

        Assert.Empty(app.Path);
        Assert.False(t.HasText("Add a mobile backend"));
        Assert.True(t.HasText("0 left"));
    }

    [AvaloniaFact]
    public void Async_action_shows_progress_then_result()
    {
        using MartletTestHost t = Demo();

        t.ClickButton("Idea");
        Assert.True(t.HasButton("…"));

        t.WaitUntil(() => t.HasButton("Idea"));
        Assert.True(t.HasText("2 left"));
    }

    [AvaloniaFact]
    public void Filters_and_purge()
    {
        using MartletTestHost t = Demo();

        t.ClickButton("Done");
        Assert.True(t.HasText("Write the layout engine"));
        Assert.False(t.HasText("Add a mobile backend"));

        t.ClickButton("Active");
        Assert.False(t.HasText("Write the layout engine"));
        Assert.True(t.HasText("Add a mobile backend"));

        t.ClickButton("All");
        t.ClickButton("Purge");
        Assert.False(t.HasText("Write the layout engine"));
        Assert.True(t.HasText("Add a mobile backend"));
        Assert.False(t.HasButton("Purge"));
    }

    [AvaloniaFact]
    public void Changing_theme_keeps_child_component_state()
    {
        using MartletTestHost t = Demo();
        t.ClickButton("+");

        t.ClickButton("Dark");
        Assert.Equal(Theme.Dark.Palette.Page.ToAvaloniaColor(), t.Host.Background.ColorOf());
        Assert.True(t.HasText("1"));

        t.ClickButton("+");
        Assert.True(t.HasText("2"));
    }

    [AvaloniaFact]
    public void The_theme_choice_is_plain_state()
    {
        Themes catalog = DemoThemes.Create();
        using var t = new MartletTestHost(new TodoApp(new AppSettings(), new TaskStore()), 560, 720, catalog);
        foreach (string? label in new[] { "Standard", "Sable", "System", "Light", "Dark" })
            Assert.True(t.HasButton(label), label);
        ThemeFamily sable = catalog.FamilyNamed("Sable")!;

        t.ClickButton("Sable");
        Assert.Equal(sable.For(ColorScheme.Light).Palette.Page.ToAvaloniaColor(), t.Host.Background.ColorOf());

        t.ClickButton("Dark");
        Assert.Equal(sable.For(ColorScheme.Dark).Palette.Page.ToAvaloniaColor(), t.Host.Background.ColorOf());
    }

    [AvaloniaFact]
    public void Only_what_depends_on_the_changed_state_is_recomputed()
    {
        using MartletTestHost t = Demo();

        t.ClickButton("+");
        // The counter card only.
        Assert.Equal(1, t.Stats.Evaluated);
        // The task list is kept as it is.
        Assert.True(t.Stats.Reused >= 1);

        t.Click(t.Field);
        t.Type("x");
        // The input row only.
        Assert.Equal(1, t.Stats.Evaluated);

        t.Click(t.TextShowing("Add a mobile backend"));
        // The checked row, the "N left" footer and the progress ring; and, in the footer, the filter picker: a view
        // method with its own scope, whose options (a params array) are a new object on every update.
        Assert.Equal(4, t.Stats.Evaluated);
    }

    [AvaloniaFact]
    public void The_progress_ring_shows_its_percentage()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(TodoDemo.Design.Widgets.ProgressRing(1, 4))));

        Assert.True(t.HasText("25%"));
    }

    [AvaloniaFact]
    public void The_about_card_counts_the_seconds_while_it_is_open_and_stops_when_it_closes()
    {
        using MartletTestHost t = Demo();

        t.Press(Key.F1, PhysicalKey.F1);
        t.WaitUntil(() => t.HasText("Open for 1 s"), timeoutMs: 3000);
        t.ClickButton("Close");
        t.Settle();

        Assert.DoesNotContain(t.Texts, text => text.Text?.StartsWith("Open for", StringComparison.Ordinal) == true);
        Assert.Empty(t.Errors);
    }
    [AvaloniaFact]
    public void The_View_menu_zooms_the_interface_and_its_title_shows_the_zoom()
    {
        var settings = new AppSettings();
        using var t = new MartletTestHost(new TodoApp(settings, new TaskStore()), 560, 720, DemoThemes.Create());

        // Ctrl+= is Zoom In, an item of the View menu.
        t.Press(Key.OemPlus, PhysicalKey.Equal, MartletTestHost.Command);
        t.Press(Key.OemPlus, PhysicalKey.Equal, MartletTestHost.Command);

        Assert.Equal(1.2, settings.Zoom, ZoomPrecision);
        Assert.Equal(settings.Zoom, t.Host.Zoom);
        Assert.Contains(ZoomMenuTitle(1.2), MenuHeaders(t));

        // Ctrl 0 is Actual Size.
        t.Press(Key.D0, PhysicalKey.Digit0, MartletTestHost.Command);

        Assert.Equal(1, settings.Zoom);
        Assert.Contains(ZoomMenuTitle(1), MenuHeaders(t));
    }

    // The title of the Zoom submenu, with the access key of Avalonia.
    private static string ZoomMenuTitle(double zoom) => string.Format(CultureInfo.CurrentCulture, "_Zoom ({0:P0})", zoom);

    // The headers of the drawn menu bar, submenus included, open or not.
    private static IEnumerable<object?> MenuHeaders(MartletTestHost t)
    {
        static IEnumerable<Avalonia.Controls.MenuItem> Items(ItemsControl parent) =>
            parent.Items.OfType<Avalonia.Controls.MenuItem>().SelectMany(item => Items(item).Prepend(item));

        return Items(t.Controls.OfType<MartletMenuBar>().Single()).Select(item => item.Header);
    }
}
