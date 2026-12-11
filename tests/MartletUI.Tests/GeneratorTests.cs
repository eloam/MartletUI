// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static MartletUI.Tests.Snippets;

namespace MartletUI.Tests;

/// <summary>
/// The [State] generator and its diagnostics, on code snippets compiled in memory.
/// </summary>
public class GeneratorTests
{
    [Fact]
    public void Valid_state_compiles_without_diagnostics()
    {
        IReadOnlyList<Diagnostic> diags = Compile("""
            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                [State] public partial string Name { get; private set; } = "";
                public override View Body => Button($"{Name} {Count}", () => Count++);
            }
            public partial class Outer { public partial class Model { [State] public partial bool Done { get; set; } } }
            """);
        Assert.Empty(diags);
    }

    [Fact]
    public void State_property_must_be_partial() =>
        Assert.Contains("MVU001", Ids("""
            public partial class C : Component
            {
                [State] int Count { get; set; }
                public override View Body => Text($"{Count}");
            }
            """));

    [Fact]
    public void Containing_type_must_be_partial() =>
        Assert.Contains("MVU002", Ids("""
            public class C : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text("");
            }
            """));

    [Fact]
    public void State_property_must_not_have_a_body() =>
        Assert.Contains("MVU003", Ids("""
            public partial class C : Component
            {
                [State] partial int Count { get => 1; set { } }
                public override View Body => Text("");
            }
            """));

    [Fact]
    public void Displayed_plain_field_modified_in_an_action_warns() =>
        Assert.Contains("MVU010", Ids("""
            public class C : Component
            {
                int count;
                public override View Body => Button($"{count}", () => count++);
            }
            """));

    [Fact]
    public void Displayed_plain_list_modified_warns() =>
        Assert.Contains("MVU011", Ids("""
            public class C : Component
            {
                readonly List<string> items = new();
                public override View Body => VStack(Text($"{items.Count}"), Button("+", () => items.Add("x")));
            }
            """));

    [Fact]
    public void Displayed_collections_changed_in_place_warn_with_what_to_write()
    {
        string[] messages = [.. Compile("""
            public partial class C : Component
            {
                [State] partial List<string> Tags { get; set; } = [];
                [State] partial string[] Colors { get; set; } = [];
                private readonly Dictionary<string, int> _scores = [];
                private HashSet<int> Picked { get; } = [];

                public override View Body => VStack(() =>
                {
                    Text($"{Tags.Count} {Colors.Length} {_scores.Count} {Picked.Count}");
                    Button("Edit", () =>
                    {
                        Tags.Add("x");
                        Colors[0] = "red";
                        _scores["a"] += 1;
                        Picked.Add(1);
                    });
                });
            }
            """).Where(d => d.Id == "MVU011").Select(d => d.GetMessage(CultureInfo.InvariantCulture)).Order()];

        Assert.Equal(
            [
                "Collection '_scores' is read by the view but is not observable, so changing it in place does not update the UI; assign a new collection to a [State] property instead, or call 'Refresh()'",
                "Collection 'Colors' is read by the view but is not observable, so changing it in place does not update the UI; use 'StateList<string>'",
                "Collection 'Picked' is read by the view but is not observable, so changing it in place does not update the UI; assign a new collection to a [State] property instead, or call 'Refresh()'",
                "Collection 'Tags' is read by the view but is not observable, so changing it in place does not update the UI; use 'StateList<string>'",
            ],
            messages);
    }

    [Fact]
    public void Observed_or_replaced_collections_do_not_warn() =>
        Assert.Empty(Ids("""
            public partial class C : Component
            {
                [State] partial System.Collections.Immutable.ImmutableArray<string> Tags { get; set; } = [];
                [State] partial string[] Colors { get; set; } = [];
                private readonly StateList<int> _numbers = [];
                private readonly List<string> _log = [];

                public override View Body => VStack(() =>
                {
                    Text($"{Tags.Length} {Colors.Length} {_numbers.Count} {_log.Count}");
                    Button("Edit", () =>
                    {
                        Tags = Tags.Add("x");
                        Colors = [.. Colors, "red"];
                        _numbers.Add(1);
                        _log.Add("edited");
                        Refresh();
                    });
                });
            }
            """));

    [Fact]
    public void Field_not_displayed_does_not_warn() =>
        Assert.Empty(Ids("""
            public class C : Component
            {
                int clicks;
                public override View Body => Button("+", () => clicks++);
            }
            """));

    [Fact]
    public void Plain_field_with_Refresh_does_not_warn() =>
        Assert.Empty(Ids("""
            public class C : Component
            {
                int value;
                public void Set(int v) { value = v; Refresh(); }
                public override View Body => Text($"{value}");
            }
            """));

    [Fact]
    public void Bindings_are_generated_for_private_and_public_states() =>
        Assert.Empty(Compile("""
            public partial class Form : Component
            {
                [State] partial string Draft { get; set; } = "";
                [State] partial bool Agreed { get; set; }
                public override View Body => VStack(TextField(Bind.Draft, "Nom"), Checkbox(Bind.Agreed));
            }
            public partial class Todo { [State] public partial bool Done { get; set; } }
            public class List : Component
            {
                readonly Todo todo = new();
                public override View Body => Checkbox(todo.Bind.Done);
            }
            """));

    [Fact]
    public void Bindings_of_private_states_stay_private() =>
        Assert.Contains("CS0122", Ids("""
            public partial class Form : Component
            {
                [State] partial string Draft { get; set; } = "";
                public override View Body => Text(Draft);
            }
            public class Other { object M(Form f) => f.Bind; }
            """));

    [Fact]
    public void A_private_state_of_a_private_type_lives_beside_public_states() =>
        Assert.Empty(Compile("""
            public partial class Page : Component
            {
                private enum Tab { First, Second }
                [State] private partial Tab Selected { get; set; }
                [State] public partial string Title { get; set; } = "";
                public override View Body => VStack(Text($"{Selected}"), TextField(Bind.Title));
            }
            public partial class Outer
            {
                private enum Mode { Simple }
                private partial class Panel : Component
                {
                    public enum Tab { First, Second }
                    [State] public partial Tab Selected { get; set; }
                    [State] public partial Mode Mode { get; set; }
                    public override View Body => Choice(Bind.Selected, Bind.Mode);
                    private static View Choice(Binding<Tab> tab, Binding<Mode> mode) => Text($"{tab.Value} {mode.Value}");
                }
            }
            """));

    [Fact]
    public void The_binding_of_a_state_of_a_private_type_beside_public_states_says_what_to_write()
    {
        Diagnostic error = Compile("""
            public partial class Page : Component
            {
                private enum Tab { First, Second }
                [State] private partial Tab Selected { get; set; }
                [State] public partial string Title { get; set; } = "";
                public override View Body => Text($"{Bind.Selected}");
            }
            """).Single(d => d.Severity == DiagnosticSeverity.Error);

        Assert.Equal("CS0619", error.Id);
        Assert.Contains("Make the type internal", error.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void States_and_view_methods_take_the_keywords_as_names() =>
        Assert.Empty(Compile("""
            public partial class Page : Component
            {
                [State] public partial string @event { get; set; } = "";
                public override View Body => VStack(() =>
                {
                    Row(@event);
                    @switch(1).Padding(4);
                    TextField(Bind.@event);
                });
                public View Row(string @class) => Text(@class);
                private View @switch(int @case) => Text($"{@case}");
            }
            """));

    [Fact]
    public void Derived_component_bindings_hide_the_base_ones_without_warning() =>
        Assert.Empty(Compile("""
            public partial class Base : Component
            {
                [State] public partial int A { get; set; }
                public override View Body => Text($"{A}");
            }
            public partial class Derived : Base
            {
                [State] public partial int B { get; set; }
            }
            """));

    [Fact]
    public void Init_only_states_get_no_binding() =>
        Assert.Contains("CS0103", Ids("""
            public partial class C : Component
            {
                [State] public partial string Name { get; init; } = "";
                public override View Body => TextField(Bind.Name, "x");
            }
            """));

    [Fact]
    public void State_passed_to_a_TextField_without_its_binding_says_what_to_write()
    {
        // Does not compile (no change function): MVU012 says what to write, next to the compiler error.
        Diagnostic diagnostic = Assert.Single(Compile("""
            public partial class Form : Component
            {
                [State] partial string Name { get; set; } = "";
                public override View Body => TextField(Name, "Nom");
            }
            """), d => d.Id == "MVU012");
        Assert.Contains("Bind.Name", diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void State_passed_to_a_Checkbox_without_its_binding_is_reported_even_though_it_compiles()
    {
        // Compiles, but the checkbox would only display the state: the silent case.
        Diagnostic diagnostic = Assert.Single(Compile("""
            public partial class Todo { [State] public partial bool Done { get; set; } }
            public class List : Component
            {
                readonly Todo todo = new();
                public override View Body => Checkbox(todo.Done, label: "Fait");
            }
            """));
        Assert.Equal("MVU012", diagnostic.Id);
        Assert.Contains("todo.Bind.Done", diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Bound_or_explicit_uses_do_not_warn() =>
        Assert.Empty(Ids("""
            public partial class Form : Component
            {
                [State] partial string Name { get; set; } = "";
                [State] partial bool Agreed { get; set; }
                public override View Body => VStack(
                    TextField(Bind.Name, "Nom"),                         // Binding.
                    TextField(Name, v => Name = v.Trim(), "Nom nettoyé"), // Explicit change function.
                    Checkbox(Agreed, null, "Lecture seule voulue"),       // Explicitly read-only.
                    Text(Name),                                           // Control that cannot take a binding.
                    TextField(Name.ToUpper(), null));                     // Computed value.
            }
            """));

    [Theory]
    [InlineData("Text(Bind.Count.ToString())", "Bind.Count", "Count")]
    [InlineData("Text($\"Count: {Bind.Count}\")", "Bind.Count", "Count")]
    [InlineData("Text(\"Count: \" + Bind.Count)", "Bind.Count", "Count")]
    [InlineData("Text($\"{todo.Bind.Done}\")", "todo.Bind.Done", "todo.Done")]
    [InlineData("Text($\"{count}\")", "count", "count.Value")]
    public void Binding_converted_to_text_is_reported_with_what_to_read(string view, string binding, string read)
    {
        // The binding shows the name of its type (Binding`1[System.Int32]), not the value of the state. The compiler may
        // add CS8604: the ToString of a structure is declared as returning a string that can be null.
        Diagnostic diagnostic = Assert.Single(Compile($$"""
            public partial class Todo { [State] public partial bool Done { get; set; } }
            public partial class Counter : Component
            {
                private readonly Todo todo = new();
                [State] partial int Count { get; set; }
                public override View Body
                {
                    get
                    {
                        Binding<int> count = Bind.Count;
                        return VStack({{view}}, Button("+", () => count.Set(count.Value + 1)));
                    }
                }
            }
            """), d => d.Id != "CS8604");

        Assert.Equal("MVU019", diagnostic.Id);
        Assert.Equal(
            $"Binding '{binding}' is converted to text, which shows the name of its type; use '{read}' to read its value",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Binding_appended_to_a_string_is_reported() =>
        Assert.Contains("MVU019", Ids("""
            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text(Describe());
                private string Describe()
                {
                    string text = "Count: ";
                    text += Bind.Count;
                    return text;
                }
            }
            """));

    [Fact]
    public void Value_of_a_state_or_of_a_binding_converted_to_text_is_not_reported() =>
        Assert.Empty(Ids("""
            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                [State] partial string Name { get; set; } = "";
                public override View Body => VStack(
                    Text(Count.ToString()),
                    Text($"{Count}"),
                    Text("Count: " + Count),
                    Text(Bind.Count.Value.ToString()),
                    Text($"{Bind.Count.Value}"),
                    TextField(Bind.Name));
            }
            """));

    [Fact]
    public void View_created_as_a_statement_is_reported_with_what_to_write()
    {
        Diagnostic diagnostic = Assert.Single(Compile("""
            public class C : Component
            {
                public override View Body => VStack(Header());

                private View Header()
                {
                    Text("Title");
                    return Divider();
                }
            }
            """));
        Assert.Equal("MVU013", diagnostic.Id);
        string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains("'Text'", message);
        Assert.Contains("'VStack'", message);
    }

    [Fact]
    public void A_generic_method_that_returns_its_argument_is_not_a_view_factory() =>
        Assert.Empty(Ids("""
            public static class Check
            {
                public static T Single<T>(IEnumerable<T> items) => System.Linq.Enumerable.Single(items);
            }

            public class C
            {
                public void Test(IReadOnlyList<View> views)
                {
                    // A test that checks a collection of views, as 'Assert.Single' does.
                    Check.Single(views);
                    System.Linq.Enumerable.First(views);
                }
            }
            """));

    [Fact]
    public void A_modifier_whose_view_is_not_used_is_still_reported() =>
        Assert.Contains("MVU013", Ids("""
            public class C
            {
                public void Make()
                {
                    Text("Title").Padding(4);
                }
            }
            """));

    [Fact]
    public void View_lost_in_an_action_is_reported() =>
        Assert.Contains("MVU013", Ids("""
            public class C : Component
            {
                public override View Body => Button("Add", () => Text("Added"));
            }
            """));

    [Fact]
    public void Used_or_discarded_views_are_not_reported() =>
        Assert.Empty(Ids("""
            public class C : Component
            {
                public override View Body => VStack(Header());

                private View Header()
                {
                    var title = Text("Title");
                    _ = Text("Ignored on purpose");
                    return title;
                }
            }
            """));

    [Fact]
    public void View_statements_of_a_block_are_not_reported() =>
        Assert.Empty(Ids("""
            public partial class C : Component
            {
                [State] partial string Email { get; set; } = "";
                public override View Body => VStack(() =>
                {
                    Text("Title").Bold();
                    if (Email.Length == 0)
                        Text("Required");
                    TextField(Bind.Email, "Email");
                    HStack(content: () => Text("Named"));
                });
            }
            """));

    [Fact]
    public void View_methods_of_every_kind_compile_in_a_block() =>
        Assert.Empty(Compile("""
            public static class Views
            {
                public static View Labeled<T>(T value, params string[] labels) => Text($"{labels.Length} {value}");

                public static View Framed(this View content) => VStack(content).Padding(4);

                public static StackView Column(View content) => VStack(content);

                public static View Wide(int a, int b, int c, int d, int e, int f, int g, int h, int i) => Text($"{a + i}");
            }

            public partial class Page : Component
            {
                [State] partial int Count { get; set; }

                public override View Body => VStack(() =>
                {
                    Counter();
                    Counter().Padding(8);
                    Views.Labeled(Count, "a", "b");
                    Text("Framed").Framed();
                    Views.Column(Text("Column")).Spacing(4);
                    Views.Wide(1, 2, 3, 4, 5, 6, 7, 8, 9);
                    Pair<int>(Count);
                });

                private View Counter() => Text($"{Count}");

                internal static View Pair<T>(T value) => Text($"{value}");
            }
            """));

    [Fact]
    public void View_methods_with_like_names_have_their_own_interceptors() =>
        Assert.Empty(Compile("""
            public static class A_B { public static View Row(int value) => Text("a"); }
            public static class A
            {
                public static class B { public static View Row(int value) => Text("b"); }
            }
            public class Page : Component
            {
                public override View Body => VStack(() =>
                {
                    A_B.Row(1);
                    A.B.Row(2);
                    Cell<int>(1);
                    Cell<int, string>(2);
                });
                public View Cell<T>(T value) => Text($"{value}");
                public View Cell<T, U>(T value) => Text($"{value}");
            }
            """));

    [Fact]
    public void A_view_method_of_an_interface_with_static_abstract_members_compiles_in_a_block() =>
        Assert.Empty(Compile("""
            public interface IRow
            {
                static abstract View Empty { get; }
                View Draw(string text);
            }
            public interface IWideRow : IRow;
            public class Page(IRow row, IWideRow wide) : Component
            {
                public override View Body => VStack(() =>
                {
                    row.Draw("a");
                    Boxed(wide).Padding(4);
                });
                public View Boxed(IWideRow value) => value.Draw("b");
            }
            """));

    [Fact]
    public void A_view_method_that_takes_a_span_compiles_in_a_block() =>
        Assert.Empty(Compile("""
            public class Page : Component
            {
                public override View Body => VStack(() =>
                {
                    Row(1, 2);
                    Row(3).Padding(4);
                });
                public View Row(params ReadOnlySpan<int> values) => Text($"{values.Length}");
            }
            """));

    [Fact]
    public void View_statements_outside_the_block_itself_are_reported()
    {
        IReadOnlyList<Diagnostic> diagnostics = Compile("""
            public class C : Component
            {
                public override View Body => VStack(() =>
                {
                    Button("Add", () => { Text("In an action"); });
                    foreach (string name in new[] { "a" })
                        Text("In a loop");
                });
            }
            """);

        // The view of the action is lost; the loop is reported as a whole by MVU014.
        Assert.Equal(["MVU013", "MVU014"], diagnostics.Select(d => d.Id).Order());
    }

    [Fact]
    public void Component_with_state_created_in_a_view_is_reported_with_what_to_write()
    {
        Diagnostic diagnostic = Assert.Single(Compile("""
            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{Count}");
            }

            public class Page : Component
            {
                public override View Body => VStack(new Counter());
            }
            """));
        Assert.Equal("MVU016", diagnostic.Id);
        string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains("'Counter'", message);
        Assert.Contains("field", message);
    }

    [Fact]
    public void Component_with_state_created_for_each_row_is_reported() =>
        Assert.Contains("MVU016", Ids("""
            public partial class Row : Component
            {
                [State] partial bool Open { get; set; }
                public override View Body => Text(Open ? "open" : "closed");
            }

            public class Page : Component
            {
                private readonly int[] _items = [1, 2];
                public override View Body => VStack(ForEach(_items, item => new Row()));
            }
            """));

    [Fact]
    public void Components_kept_stateless_or_created_in_actions_are_not_reported() =>
        Assert.Empty(Ids("""
            public partial class Counter : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{Count}");
            }

            public class Label : Component
            {
                public override View Body => Text("Label");
            }

            public class Page : Component
            {
                private readonly Counter _counter = new();
                private readonly List<Counter> _added = [];
                private Counter? _lazy;

                public override View Body => VStack(
                    _counter,
                    _lazy ??= new Counter(),
                    new Label(),
                    Button("Add", () => _added.Add(new Counter())));
            }
            """));

    [Fact]
    public void Component_created_by_a_navigation_destination_that_returns_a_component_is_not_reported() =>
        Assert.Empty(Ids("""
            public partial class Editor(int id) : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{id} {Count}");
            }

            public class Page : Component
            {
                public StateList<int> Path { get; } = [];
                public override View Body => NavigationStack(Path, Text("Home"), id => new Editor(id));
            }
            """));

    [Fact]
    public void Component_created_by_a_navigation_destination_that_returns_a_view_is_reported() =>
        Assert.Contains("MVU016", Ids("""
            public partial class Editor(int id) : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{id} {Count}");
            }

            public class Page : Component
            {
                public StateList<int> Path { get; } = [];
                public override View Body => NavigationStack(Path, Text("Home"), id => id switch
                {
                    0 => Text("Empty"),
                    _ => new Editor(id),
                });
            }
            """));

    [Fact]
    public void Component_created_by_a_destination_of_a_type_that_returns_a_view_is_reported_and_not_one_that_returns_it()
    {
        const string editor = """
            public partial class Editor(int id) : Component
            {
                [State] partial int Count { get; set; }
                public override View Body => Text($"{id} {Count}");
            }
            """;

        Assert.Contains("MVU016", Ids(editor + """
            public class Page : Component
            {
                public override View Body => NavigationStack(Text("Home")).Destination<int>(id => VStack(new Editor(id)));
            }
            """));
        Assert.DoesNotContain("MVU016", Ids(editor + """
            public class Page : Component
            {
                public override View Body => NavigationStack(Text("Home")).Destination<int>(id => new Editor(id));
            }
            """));
    }

    [Fact]
    public void Task_that_ignores_its_token_warns_with_what_to_write()
    {
        Diagnostic diagnostic = Assert.Single(Compile("""
            public class C : Component
            {
                public override View Body => Text("x").Task(async _ => await System.Threading.Tasks.Task.Delay(1000));
            }
            """));
        Assert.Equal("MVU017", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("pass the token", diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Task_of_a_component_that_ignores_its_token_warns() =>
        Assert.Contains("MVU017", Ids("""
            public class Child : Component { public override View Body => Text("child"); }
            public class C : Component
            {
                private readonly Child _child = new();
                public override View Body => _child.Task("key", async _ => await System.Threading.Tasks.Task.Delay(1000));
            }
            """));

    [Fact]
    public void Task_that_uses_its_token_or_is_a_method_does_not_warn() =>
        Assert.Empty(Ids("""
            public class C : Component
            {
                public override View Body => VStack(
                    Text("a").Task(async cancellation => await System.Threading.Tasks.Task.Delay(1000, cancellation)),
                    Text("b").Task("key", async cancellation => await System.Threading.Tasks.Task.Delay(1000, cancellation)),
                    Text("c").Task(RunAsync));

                private static System.Threading.Tasks.Task RunAsync(System.Threading.CancellationToken cancellation) =>
                    System.Threading.Tasks.Task.CompletedTask;
            }
            """));

    [Fact]
    public void State_changed_while_a_view_is_computed_is_reported() =>
        Assert.Equal(
            [
                "A++", "A = 1", "(A, B) = (1, 2)", "(A, B) = (1, 2)", "Name ??= \"x\"", "todo.Done = true",
                "Items.Add(\"a\")", "Items[0] = \"b\"", "Bind.A.Set(3)", "Refresh()",
            ],
            ChangedInView("""
            public partial class Todo
            {
                [State] public partial bool Done { get; set; }
            }

            public partial class C : Component
            {
                [State] partial int A { get; set; }
                [State] partial int B { get; set; }
                [State] partial string? Name { get; set; }
                StateList<string> Items { get; } = [];
                List<Todo> Todos { get; } = [];

                public override View Body
                {
                    get
                    {
                        A++;
                        A = 1;
                        (A, B) = (1, 2);
                        Name ??= "x";
                        return VStack(Header(), ForEach(Todos, todo =>
                        {
                            todo.Done = true;
                            return Text($"{todo.Done}");
                        }));
                    }
                }

                View Header()
                {
                    Items.Add("a");
                    Items[0] = "b";
                    Bind.A.Set(3);
                    Refresh();
                    return Text(Name ?? "");
                }
            }
            """));

    [Fact]
    public void State_changed_outside_the_computation_of_a_view_is_accepted() =>
        Assert.Empty(ChangedInView("""
            public partial class Todo
            {
                [State] public partial bool Done { get; set; }
                public string Body { get { Done = true; return ""; } }
            }

            public partial class C : Component
            {
                private int _plain;
                [State] partial int A { get; set; }
                StateList<string> Items { get; } = [];

                public C()
                {
                    A = 1;
                }

                public override View Body
                {
                    get
                    {
                        // Objects created by the view: nothing depends on them yet.
                        var todo = new Todo { Done = true };
                        todo.Done = false;
                        StateList<int> numbers = [1];
                        numbers.Add(2);
                        _plain = numbers.Count;
                        return VStack(
                            Button("+", () => A++),
                            Button("add", () =>
                            {
                                Items.Add("a");
                                Refresh();
                            }),
                            Button("reset", Reset),
                            Text($"{A} {todo.Done}").OnTap(() => A = 2).OnAppear(() => Bind.A.Set(0)),
                            Text("b").Task(async cancellation =>
                            {
                                await System.Threading.Tasks.Task.Delay(1, cancellation);
                                A = 3;
                            }));
                    }
                }

                void Reset() => A = 0;
            }
            """));

    [Fact]
    public void The_states_of_a_class_are_generated_in_one_file_and_their_bindings_in_another() =>
        Assert.Equal(
            ["App.Form.Bind.g.cs", "App.Form.State.g.cs", "App.Form.Line.Bind.g.cs", "App.Form.Line.State.g.cs"],
            Generate("""
            namespace App
            {
                public partial class Form
                {
                    [State] public partial string Draft { get; set; }
                    [State] public partial int Count { get; set; }
                    public partial class Line
                    {
                        [State] public partial bool Done { get; set; }
                    }
                }

                // Another part of the same class.
                public partial class Form
                {
                    [State] private partial double Level { get; set; }
                }
            }
            """).Keys.Order(StringComparer.Ordinal).OrderBy(name => name.Contains("Line", StringComparison.Ordinal)));

    [Fact]
    public void The_generated_state_code_declares_no_field()
    {
        // Hot reload cannot rename or remove a field: a field named after a state property would make renaming or
        // removing the property restart the application (ENC0020, checked with 'dotnet watch', .NET 10 and 11).
        string code = Generate("""
            public partial class Form
            {
                [State] public partial string Draft { get; set; } = "";
            }
            """)["Form.State.g.cs"];

        Assert.Empty(CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<FieldDeclarationSyntax>());
    }

    [Fact]
    public void The_generated_file_of_a_class_contains_its_states_in_the_order_of_their_declarations()
    {
        string code = Generate("""
            public partial class Form
            {
                [State] public partial string Draft { get; set; }
                [State] public partial int Count { get; set; }
            }
            """)["Form.State.g.cs"];

        Assert.Equal(1, code.Split("partial class Form").Length - 1);
        int draft = code.IndexOf("public partial string Draft", StringComparison.Ordinal);
        int count = code.IndexOf("public partial int Count", StringComparison.Ordinal);
        Assert.InRange(draft, 0, count);
    }

    [Fact]
    public void Classes_that_differ_by_their_type_parameters_only_have_their_own_states() =>
        Assert.Empty(Ids("""
            public partial class Cell
            {
                [State] public partial int Value { get; set; }
            }

            public partial class Cell<T>
            {
                [State] public partial int Value { get; set; }
                public Binding<int> Bound => Bind.Value;
            }

            public partial class Cell<T, U>
            {
                [State] public partial int Value { get; set; }
            }
            """));

    [Fact]
    public void Bind_and_StateBindings_are_reserved_in_classes_with_state()
    {
        var reserved = Compile("""
            public partial class Form : Component
            {
                [State] partial string Draft { get; set; } = "";
                private StateBindings Bind => new();
                private readonly struct StateBindings { }
                public override View Body => Text(Draft);
            }
            """).Where(d => d.Id == "MVU004").ToList();

        Assert.Equal(2, reserved.Count);
        Assert.Contains(reserved, d => d.GetMessage(CultureInfo.InvariantCulture).StartsWith("'Bind' is reserved", StringComparison.Ordinal));
        Assert.Contains(reserved, d => d.GetMessage(CultureInfo.InvariantCulture).StartsWith("'StateBindings' is reserved", StringComparison.Ordinal));
    }

    [Fact]
    public void Reserved_names_are_free_in_classes_without_settable_state() =>
        Assert.DoesNotContain("MVU004", Ids("""
            public class Plain { public int Bind => 1; }
            public partial class InitOnly
            {
                [State] public partial string Name { get; init; } = "";
                public string StateBindings => "";
            }
            """));

    [Fact]
    public void Themes_Select_points_to_the_declarative_way()
    {
        Diagnostic error = Assert.Single(Compile("""
            public class C { void M(Themes themes) => themes.Select("Sable"); }
            // Obsolete member, as an error.
            """), d => d.Id == "CS0619");
        Assert.Contains(".Theme(", error.GetMessage(CultureInfo.InvariantCulture));
    }

    private static string[] ChangedInView(string code) =>
    [
        .. Compile(code).Where(d => d.Id == "MVU018")
            .OrderBy(d => d.Location.SourceSpan.Start)
            .Select(d => d.Location.SourceTree!.ToString().Substring(d.Location.SourceSpan.Start, d.Location.SourceSpan.Length)),
    ];
}
