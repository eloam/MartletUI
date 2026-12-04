// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Collections.Immutable;
using MartletUI.CodeFixes;
using MartletUI.Generators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CodeRefactorings;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using static MartletUI.Tests.Snippets;

namespace MartletUI.Tests;

/// <summary>
/// The code fixes and the refactoring of view builder blocks, applied to code snippets in a workspace; the fixed code
/// compiles without diagnostics.
/// </summary>
public class CodeFixTests
{
    private const string CounterComponent = """
        public class Counter : Component
        {
            public override View Body => Text("0");
        }

        """;

    private const string CounterWithState = """
        public partial class Counter(int start = 0) : Component
        {
            public const int Start = 3;

            [State] partial int Count { get; set; } = start;

            public override View Body => Text($"{Count}");
        }

        """;

    // The folder of the snippets, which holds their .editorconfig.
    private static readonly string s_snippetFolder = Path.Combine(Path.GetTempPath(), "Snippets");

    // The line endings that the .editorconfig of the repository requires.
    private const string EditorConfig = "root = true\n\n[*.cs]\nend_of_line = lf\n";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_component_alone_in_a_block_is_wrapped_in_Show()
    {
        string? code = await FixAsync(new ShowCodeFixProvider(), "CS0201", CounterComponent + """
            public class Page : Component
            {
                private readonly Counter _counter = new();

                public override View Body => VStack(() =>
                {
                    Text("Title");
                    _counter;
                });
            }
            """);

        Assert.Equal(CounterComponent + """
            public class Page : Component
            {
                private readonly Counter _counter = new();

                public override View Body => VStack(() =>
                {
                    Text("Title");
                    Show(_counter);
                });
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_conditional_alone_in_a_block_is_wrapped_in_Show()
    {
        string? code = await FixAsync(new ShowCodeFixProvider(), "CS0201", """
            public class Page(bool compact) : Component
            {
                public override View Body => VStack(() =>
                {
                    !compact ? Text("Long") : null;
                });
            }
            """);

        Assert.Equal("""
            public class Page(bool compact) : Component
            {
                public override View Body => VStack(() =>
                {
                    Show(!compact ? Text("Long") : null);
                });
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_loop_in_a_block_is_converted_to_ForEach()
    {
        string? code = await FixAsync(new ForEachCodeFixProvider(), "MVU014", """
            public class Page : Component
            {
                private readonly StateList<string> _names = ["Ada", "Grace"];

                public override View Body => VStack(() =>
                {
                    foreach (string name in _names)
                    {
                        Text(name);
                        if (name.Length > 3)
                            Text("Long");
                    }
                });
            }
            """);

        Assert.Equal("""
            public class Page : Component
            {
                private readonly StateList<string> _names = ["Ada", "Grace"];

                public override View Body => VStack(() =>
                {
                    ForEach(_names, name =>
                    {
                        Text(name);
                        if (name.Length > 3)
                            Text("Long");
                    });
                });
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_loop_of_one_view_becomes_a_ForEach_of_one_view()
    {
        string? code = await FixAsync(new ForEachCodeFixProvider(), "MVU014", """
            public class Page : Component
            {
                private readonly StateList<string> _names = ["Ada", "Grace"];

                public override View Body => VStack(() =>
                {
                    foreach (var name in _names)
                        Text(name);
                });
            }
            """);

        Assert.Equal("""
            public class Page : Component
            {
                private readonly StateList<string> _names = ["Ada", "Grace"];

                public override View Body => VStack(() =>
                {
                    ForEach(_names, name => Text(name));
                });
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_loop_that_breaks_is_not_converted() =>
        Assert.Null(await FixAsync(new ForEachCodeFixProvider(), "MVU014", """
            public class Page : Component
            {
                private readonly StateList<string> _names = ["Ada", "Grace"];

                public override View Body => VStack(() =>
                {
                    foreach (string name in _names)
                    {
                        if (name.Length == 0)
                            break;
                        Text(name);
                    }
                });
            }
            """));

    [Fact]
    public async Task Arguments_with_a_condition_are_converted_to_a_block()
    {
        string? code = await RefactorAsync(new ConvertToBlockRefactoringProvider(), "compact ?", CounterComponent + """
            public class Page(bool compact) : Component
            {
                private readonly Counter _counter = new();

                public override View Body =>
                    VStack(
                        Text("Title"),
                        // Only in the full layout.
                        compact ? null : Text("Subtitle"),
                        _counter)
                    .Spacing(8);
            }
            """);

        Assert.Equal(CounterComponent + """
            public class Page(bool compact) : Component
            {
                private readonly Counter _counter = new();

                public override View Body =>
                    VStack(() =>
                    {
                        Text("Title");
                        // Only in the full layout.
                        if (!compact)
                            Text("Subtitle");
                        Show(_counter);
                    })
                    .Spacing(8);
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task Arguments_without_a_condition_are_not_converted() =>
        Assert.Null(await RefactorAsync(new ConvertToBlockRefactoringProvider(), "Title", """
            public class Page : Component
            {
                public override View Body => VStack(Text("Title"), Text("Subtitle"));
            }
            """));

    [Fact]
    public async Task A_state_property_and_its_class_are_made_partial()
    {
        string? code = await FixAsync(new MakePartialCodeFixProvider(), "MVU001", """
            public class Form : Component
            {
                [State] int Count { get; set; } = 1;

                public override View Body => Text($"{Count}");
            }
            """);

        Assert.Equal("""
            public partial class Form : Component
            {
                [State] partial int Count { get; set; } = 1;

                public override View Body => Text($"{Count}");
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_class_that_declares_state_is_made_partial()
    {
        string? code = await FixAsync(new MakePartialCodeFixProvider(), "MVU002", """
            public sealed class Form : Component
            {
                [State] public partial int Count { get; set; }

                public override View Body => Text($"{Count}");
            }
            """);

        Assert.Equal("""
            public sealed partial class Form : Component
            {
                [State] public partial int Count { get; set; }

                public override View Body => Text($"{Count}");
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Theory]
    [InlineData("TextField(Draft)", "TextField(Bind.Draft)")]
    [InlineData("Checkbox(todo.Done)", "Checkbox(todo.Bind.Done)")]
    public async Task State_passed_without_its_binding_gets_its_binding(string before, string after)
    {
        const string template = """
            public partial class Todo
            {
                [State] public partial bool Done { get; set; }
            }

            public partial class Form : Component
            {
                private readonly Todo todo = new();

                [State] partial string Draft { get; set; } = "";

                public override View Body => VStack({0});
            }
            """;

        string? code = await FixAsync(new BindCodeFixProvider(), "MVU012", template.Replace("{0}", before, StringComparison.Ordinal));

        Assert.Equal(template.Replace("{0}", after, StringComparison.Ordinal), code);
        Assert.Empty(Compile(code!));
    }

    [Theory]
    [InlineData("Text(Bind.Count.ToString())", "Text(Count.ToString())")]
    [InlineData("Text($\"Count: {Bind.Count}\")", "Text($\"Count: {Count}\")")]
    [InlineData("Text(\"Done: \" + todo.Bind.Done)", "Text(\"Done: \" + todo.Done)")]
    [InlineData("Text(count.ToString())", "Text(count.Value.ToString())")]
    public async Task A_binding_converted_to_text_reads_its_value(string before, string after)
    {
        const string template = """
            public partial class Todo
            {
                [State] public partial bool Done { get; set; }
            }

            public partial class Counter : Component
            {
                private readonly Todo todo = new();

                [State] partial int Count { get; set; }

                public override View Body
                {
                    get
                    {
                        Binding<int> count = Bind.Count;
                        return VStack({0}, Button("+", () => count.Set(count.Value + 1)));
                    }
                }
            }
            """;

        string? code = await FixAsync(new ReadValueCodeFixProvider(), "MVU019", template.Replace("{0}", before, StringComparison.Ordinal));

        Assert.Equal(template.Replace("{0}", after, StringComparison.Ordinal), code);
        Assert.Empty(Compile(code!));
    }

    [Theory]
    [InlineData("List<string> Tags { get; } = [];", "StateList<string> Tags { get; } = [];")]
    [InlineData("readonly List<string> Tags = new List<string>();", "readonly StateList<string> Tags = new();")]
    public async Task A_list_changed_in_place_becomes_a_StateList(string before, string after)
    {
        const string template = """
            public class TagEditor : Component
            {
                private {0}

                public override View Body => VStack(ForEach(Tags, tag => Text(tag)), Button("Add", () => Tags.Add("new")));
            }
            """;

        string? code = await FixAsync(new StateListCodeFixProvider(), "MVU011", template.Replace("{0}", before, StringComparison.Ordinal));

        Assert.Equal(template.Replace("{0}", after, StringComparison.Ordinal), code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task An_array_or_a_state_property_is_not_converted_to_a_StateList()
    {
        Assert.Null(await FixAsync(new StateListCodeFixProvider(), "MVU011", """
            public class TagEditor : Component
            {
                private readonly string[] _tags = ["a"];

                public override View Body => VStack(Text(_tags[0]), Button("Change", () => _tags[0] = "b"));
            }
            """));
        Assert.Null(await FixAsync(new StateListCodeFixProvider(), "MVU011", """
            public partial class TagEditor : Component
            {
                [State] partial List<string> Items { get; set; } = [];

                public override View Body => VStack(Text(Items[0]), Button("Change", () => Items.Add("b")));
            }
            """));
    }

    [Fact]
    public async Task A_component_created_in_a_view_is_kept_in_a_field()
    {
        string? code = await FixAsync(new ComponentFieldCodeFixProvider(), "MVU016", CounterWithState + """
            public class Page : Component
            {
                private readonly string _title = "Title";

                public override View Body => VStack(Text(_title), new Counter());
            }
            """);

        Assert.Equal(CounterWithState + """
            public class Page : Component
            {
                private readonly string _title = "Title";
                private readonly Counter _counter = new();

                public override View Body => VStack(Text(_title), _counter);
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_component_created_alone_in_a_block_is_kept_in_a_field_and_shown()
    {
        string? code = await FixAsync(new ComponentFieldCodeFixProvider(), "MVU016", CounterWithState + """
            public class Page : Component
            {
                public override View Body => VStack(() =>
                {
                    new Counter(Counter.Start);
                });
            }
            """);

        Assert.Equal(CounterWithState + """
            public class Page : Component
            {
                private readonly Counter _counter = new(Counter.Start);

                public override View Body => VStack(() =>
                {
                    Show(_counter);
                });
            }
            """, code);
        Assert.Empty(Compile(code!));
    }

    [Fact]
    public async Task A_component_created_from_an_item_is_not_moved() =>
        Assert.Null(await FixAsync(new ComponentFieldCodeFixProvider(), "MVU016", CounterWithState + """
            public class Page : Component
            {
                private readonly int[] _starts = [1, 2];

                public override View Body => VStack(ForEach(_starts, start => (View)new Counter(start)));
            }
            """));

    // Applies the fix offered for the first diagnostic with this identifier; returns the code after the usings, or null
    // if no fix is offered.
    private static async Task<string?> FixAsync(CodeFixProvider provider, string id, string code)
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddDocument(workspace, code);
        Compilation compilation = (await document.Project.GetCompilationAsync(Cancellation))!;
        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers([new StateAnalyzer(), new ViewBuilderAnalyzer()])
            .GetAllDiagnosticsAsync(Cancellation);

        List<CodeAction> actions = [];
        Diagnostic diagnostic = diagnostics.First(d => d.Id == id);
        await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), Cancellation));
        return actions.Count == 0 ? null : await ApplyAsync(document, Assert.Single(actions));
    }

    // Applies the refactoring offered at the start of a piece of text; returns the code after the usings, or null if no
    // refactoring is offered.
    private static async Task<string?> RefactorAsync(CodeRefactoringProvider provider, string at, string code)
    {
        using var workspace = new AdhocWorkspace();
        Document document = AddDocument(workspace, code);
        List<CodeAction> actions = [];
        var span = new TextSpan(Usings.Length + code.IndexOf(at, StringComparison.Ordinal), 0);
        await provider.ComputeRefactoringsAsync(new CodeRefactoringContext(document, span, actions.Add, Cancellation));
        return actions.Count == 0 ? null : await ApplyAsync(document, Assert.Single(actions));
    }

    // The snippet, with the line endings of the .editorconfig of the repository, as in the IDE: without it, the code fixes
    // write the new lines of the system (CRLF on Windows).
    private static Document AddDocument(AdhocWorkspace workspace, string code)
    {
        Project project = workspace.AddProject(ProjectInfo.Create(
            ProjectId.CreateNewId(), VersionStamp.Create(), "Snippet", "Snippet", LanguageNames.CSharp,
            compilationOptions: Snippets.CompilationOptions, parseOptions: Snippets.ParseOptions, metadataReferences: References,
            analyzerReferences: [new GeneratorReference()]));
        var editorConfig = DocumentId.CreateNewId(project.Id);
        Solution solution = project.Solution.AddAnalyzerConfigDocument(
            editorConfig, ".editorconfig", SourceText.From(EditorConfig), filePath: Path.Combine(s_snippetFolder, ".editorconfig"));
        return solution.GetProject(project.Id)!.AddDocument("Snippet.cs", Usings + code, filePath: Path.Combine(s_snippetFolder, "Snippet.cs"));
    }

    private static async Task<string> ApplyAsync(Document document, CodeAction action)
    {
        ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(Cancellation);
        Solution solution = Assert.Single(operations.OfType<ApplyChangesOperation>()).ChangedSolution;
        string text = (await solution.GetDocument(document.Id)!.GetTextAsync(Cancellation)).ToString();
        return text[Usings.Length..];
    }
}
