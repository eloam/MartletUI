// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Tasks;

/// <summary>
/// Represents the task list: an input row, the tasks that the filter shows, and a footer.
/// </summary>
/// <remarks>
/// The tasks belong to the <see cref="TaskStore"/>; the list keeps what is its own: the text being typed and the filter.
/// The parts that change often have their own scopes: typing re-evaluates the input row only, and checking a task
/// re-evaluates its row, the footer and the progress ring.
/// </remarks>
/// <param name="store">The tasks to show.</param>
/// <param name="path">The path of the navigation stack, where a task opens.</param>
public sealed partial class TodoList(TaskStore store, StateList<Todo> path) : Component
{
    /// <inheritdoc/>
    public override View Body => Card(() =>
    {
        HStack(
            Text("Tasks").Font(TextStyle.Headline),
            Spacer(),
            // Observed on its own: checking a task redraws the ring, not the card.
            Observe(() => ProgressRing(store.Todos.Count(todo => todo.Done), store.Todos.Count)));

        // A view method called in a block has its own scope, like a SwiftUI subview: typing re-evaluates this row only.
        InputRow();

        // A local variable and an if decide which views are shown, as in a SwiftUI view builder. A list builds the rows
        // in view only, however many tasks there are; its scroll position brings a new task into view.
        List<Todo> visible = [.. store.Todos.Where(IsVisible)];
        if (visible.Count == 0)
            Text("Nothing to show").Foreground(ColorRole.TextMuted).Padding(4, 8);
        else
            List(visible, Row).Spacing(0).ScrollPosition(Bind.LastShown, Align.End);

        Divider();
        Footer();
    });

    [State] private partial string Draft { get; set; } = "";

    [State] private partial Filter Filter { get; set; }

    // The identifier of the last task in view, which scrolling updates; setting it scrolls to that task.
    [State] private partial int? LastShown { get; set; }

    private bool IsVisible(Todo todo) => Filter switch
    {
        Filter.Active => !todo.Done,
        Filter.Done => todo.Done,
        _ => true,
    };

    private void Add()
    {
        if (store.Add(Draft) is { } todo)
        {
            Draft = "";
            LastShown = todo.Id;
        }
    }

    private View InputRow() =>
        HStack(
            TextField(Bind.Draft, "What needs to be done?", onSubmit: Add).Grow(),
            // A button style added by the theme.
            Button("Add", Add).Style(DemoThemes.Success),
            Button(store.Thinking ? "…" : "Idea", store.SuggestAsync).Style(ButtonStyle.Secondary));

    private View Row(Todo todo) =>
        HStack(
                Checkbox(todo.Bind.Done),
                Text(todo.Title).Foreground(todo.Done ? ColorRole.TextMuted : ColorRole.Text).Grow(),
                Button("×", () => store.Remove(todo)).Style(ButtonStyle.Ghost).Padding(8, 0).FontSize(18),
                // Opens the task in a screen of its own, pushed on the stack.
                Button("›", () => path.Add(todo)).Style(ButtonStyle.Ghost).Padding(8, 0).FontSize(18))
            .Padding(6, 4)
            .Radius(6)
            .OnTap(() => todo.Done = !todo.Done);

    private View Footer() => HStack(() =>
    {
        // A text style added by the theme.
        Text($"{store.Left} left").Foreground(ColorRole.TextMuted).Font(DemoThemes.Caption);
        Spacer();
        Segmented(Bind.Filter, ("All", Filter.All), ("Active", Filter.Active), ("Done", Filter.Done));
        if (store.HasDone)
            Button("Purge", store.Purge).Style(ButtonStyle.Danger).Padding(10, 4).Font(TextStyle.Small);
    });
}
