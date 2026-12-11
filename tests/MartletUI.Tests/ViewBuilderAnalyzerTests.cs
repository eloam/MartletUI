// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using Microsoft.CodeAnalysis;
using static MartletUI.Tests.Snippets;

namespace MartletUI.Tests;

/// <summary>
/// The diagnostics of view builder blocks (MVU014, MVU015), of <c>Show</c>, and the rules of the other diagnostics inside
/// a block, on code snippets compiled in memory.
/// </summary>
public class ViewBuilderAnalyzerTests
{
    [Fact]
    public void Statements_of_a_block_that_add_no_view_are_reported_with_what_to_write()
    {
        string[] messages = Messages("MVU014", """
            public static class Views<T>
            {
                public static View Make() => Text(typeof(T).Name);
            }

            public class C : Component
            {
                public override View Body => VStack(() =>
                {
                    Console.Beep();
                    foreach (string name in new[] { "a" })
                        Text(name);
                    Views<int>.Make();
                    try
                    {
                        Text("b");
                    }
                    finally
                    {
                    }
                });
            }
            """);

        Assert.Equal(
            [
                "'Beep' does not add a view to the block; move it out of the block, for example into an action",
                "'foreach' does not add a view to the block; show a view per item with 'ForEach(items, item => { … })'",
                "'Make' does not add a view to the block; wrap the view in 'Show(…)'",
                "'try' does not add a view to the block; move it out of the block, for example into an action",
            ],
            messages);
    }

    [Fact]
    public void View_methods_that_the_generated_code_cannot_call_are_reported_with_what_to_write()
    {
        string[] messages = Messages("MVU014", """
            public class Page : Component
            {
                private sealed record Item(string Name);
                public override View Body => VStack(() =>
                {
                    Row(new Item("a"));
                    Rows([new Item("b")]);
                    Show(Row(new Item("c")));
                });
                private View Row(Item item) => Text(item.Name);
                private View Rows(List<Item> items) => Text($"{items.Count}");
                private class Inner : Component
                {
                    public override View Body => VStack(() => { Label(); });
                    public View Label() => Text("a");
                }
            }
            """);

        Assert.Equal(
            [
                "'Row' does not add a view to the block; wrap the view in 'Show(…)'",
                "'Rows' does not add a view to the block; wrap the view in 'Show(…)'",
                "'Label' does not add a view to the block; wrap the view in 'Show(…)'",
            ],
            messages);
    }

    [Fact]
    public void A_call_of_the_method_of_the_base_class_is_reported_with_what_to_write()
    {
        string[] messages = Messages("MVU014", """
            public class Page : Component
            {
                public override View Body => VStack(() => { Header(); });
                protected virtual View Header() => Text("a");
            }
            public class DerivedPage : Page
            {
                protected override View Header() => VStack(() =>
                {
                    base.Header();
                    base.Header().Padding(4);
                    Show(base.Header());
                });
            }
            """);

        Assert.Equal(["'Header' does not add a view to the block; wrap the view in 'Show(…)'"], messages);
    }

    [Fact]
    public void A_change_of_state_in_a_block_is_reported_once_with_where_to_change_it()
    {
        IReadOnlyList<Diagnostic> diagnostics = Compile("""
            public partial class C : Component
            {
                [State] partial int Count { get; set; }
                StateList<string> Items { get; } = [];

                public override View Body => VStack(() =>
                {
                    Text($"{Count}");
                    Count++;
                    if (Items.Count == 0)
                        Items.Add("a");
                    Bind.Count.Set(2);
                    Refresh();
                });
            }
            """);

        const string where = "in an action, in '.OnAppear(…)' or in '.Task(…)'";
        Assert.All(diagnostics, d => Assert.Equal("MVU018", d.Id));
        Assert.Equal(
            [
                $"State 'Count' is changed while the view is computed, which would update the view without end; change it {where}",
                $"State 'Items' is changed while the view is computed, which would update the view without end; change it {where}",
                $"State 'Count' is changed while the view is computed, which would update the view without end; change it {where}",
                $"'Refresh' is called while the view is computed, which would update the view without end; call it {where}",
            ],
            diagnostics.OrderBy(d => d.Location.SourceSpan.Start).Select(d => d.GetMessage(CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Statements_that_describe_views_are_accepted()
    {
        Assert.Empty(Compile("""
            public enum Tab { Home, Settings }

            public partial class C : Component
            {
                [State] partial Tab Tab { get; set; }
                [State] partial string Name { get; set; } = "";
                private readonly Counter _counter = new();

                public override View Body => VStack(() =>
                {
                    string greeting = $"Hello, {Name}!";
                    System.Diagnostics.Debug.WriteLine(greeting);
                    _ = greeting.Length;
                    if (Name.Length == 0)
                    {
                        Text("Who are you?");
                        return;
                    }

                    Text(greeting).Bold();
                    Show(_counter);
                    Show(Tab == Tab.Home ? Text("Home") : null);
                    switch (Tab)
                    {
                        case Tab.Home:
                            Text("Home");
                            break;
                        case Tab.Settings:
                            throw new InvalidOperationException("Not yet.");
                    }
                });
            }

            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{Count}");
            }
            """));
    }

    [Fact]
    public void Async_block_is_reported()
    {
        string[] messages = Messages("MVU014", """
            public class C : Component
            {
                public override View Body => VStack(async () => Text("a"));
            }
            """);

        Assert.Equal(
            ["A view builder block cannot be 'async', because the views it adds after an 'await' are lost; remove 'async' and start the work with '.Task(…)'"],
            messages);
    }

    [Fact]
    public void Switch_of_a_block_that_misses_values_is_reported_with_the_values()
    {
        string[] messages = Messages("MVU015", """
            public enum Tab { Home, Settings, Profile, Help }

            public partial class C : Component
            {
                [State] partial Tab Tab { get; set; }

                public override View Body => VStack(() =>
                {
                    switch (Tab)
                    {
                        case Tab.Home:
                            Text("Home");
                            break;
                        case Tab.Help when Tab == Tab.Help:
                            Text("Help");
                            break;
                    }
                });
            }
            """);

        Assert.Equal(
            ["The switch on 'Tab' does not handle 'Tab.Settings', 'Tab.Profile' and 'Tab.Help', so these values show nothing; add a 'case' for each of them, or a 'default' section"],
            messages);
    }

    [Fact]
    public void Switch_that_handles_every_value_is_not_reported() =>
        Assert.Empty(Compile("""
            public enum Tab { Home, Settings, Profile }

            [Flags]
            public enum Style { None = 0, Bold = 1, Italic = 2 }

            public partial class C : Component
            {
                [State] partial Tab Tab { get; set; }
                [State] partial Style Style { get; set; }

                public override View Body => VStack(() =>
                {
                    switch (Tab)
                    {
                        case Tab.Home:
                            Text("Home");
                            break;
                        case Tab.Settings or Tab.Profile:
                            Text("Account");
                            break;
                    }

                    switch (Tab)
                    {
                        case Tab.Home:
                            Text("Home");
                            break;
                        default:
                            Text("Other");
                            break;
                    }

                    switch (Style)
                    {
                        case Style.Bold:
                            Text("Bold");
                            break;
                    }
                });
            }
            """));

    [Fact]
    public void Show_outside_a_block_is_reported()
    {
        string[] messages = Messages("MVU013", """
            public class C : Component
            {
                public override View Body => Button("Add", () => Show(Text("Added")));
            }
            """);

        Assert.Equal(
            ["'Show' is not called in a view builder block, so its view is never displayed; call it in a block such as 'VStack(() => { … })', or pass the view to a container"],
            messages);
    }

    [Fact]
    public void Component_with_state_created_in_a_block_is_reported() =>
        Assert.Contains("MVU016", Ids("""
            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{Count}");
            }

            public class Page : Component
            {
                public override View Body => VStack(() => Show(new Counter()));
            }
            """));

    [Fact]
    public void Plain_field_displayed_by_a_block_is_reported() =>
        Assert.Contains("MVU010", Ids("""
            public class C : Component
            {
                private int _count;

                public override View Body => VStack(() =>
                {
                    Text($"{_count}");
                    Button("+", () => _count++);
                });
            }
            """));

    [Fact]
    public void Plain_property_displayed_by_a_block_and_changed_by_a_menu_is_reported() =>
        Assert.Contains("MVU010", Ids("""
            public sealed partial class TestApp : Component
            {
                public int Count { get; set; }

                public override View Body => VStack(() =>
                {
                    MenuBar(Menu("&File", MenuItem("Increment", () => Count++)));
                    Text("Hello");
                    Text(Count.ToString());
                });
            }
            """));

    // In the order of the code: the analyzers run at the same time.
    private static string[] Messages(string id, string code) =>
    [
        .. Compile(code)
            .Where(d => d.Id == id)
            .OrderBy(d => d.Location.SourceSpan.Start)
            .Select(d => d.GetMessage(CultureInfo.InvariantCulture)),
    ];
}
