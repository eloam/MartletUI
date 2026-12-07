// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Tasks;

/// <summary>
/// Represents the tasks of the application and what can be done with them, apart from any view.
/// </summary>
/// <remarks>
/// The views read the store and call its methods; they keep only what belongs to them, such as the text being typed.
/// The store can be tested without a window, and shared by several views: the task list and the menu bar.
/// </remarks>
public sealed partial class TaskStore
{
    // The time a suggestion takes, as a network call would.
    private static readonly TimeSpan s_thinkingTime = TimeSpan.FromMilliseconds(800);

    private static readonly string[] s_ideas = ["Write the tests", "Add a ScrollView", "Prepare the demo", "Measure performance"];

    private readonly StateList<Todo> _todos =
    [
        new("Write the layout engine", done: true),
        new("Hook up the Skia GPU renderer", done: true),
        new("Add a mobile backend"),
    ];

    /// <summary>
    /// Gets the tasks, in order.
    /// </summary>
    public IReadOnlyList<Todo> Todos => _todos;

    /// <summary>
    /// Gets the number of tasks still to do.
    /// </summary>
    public int Left => _todos.Count(todo => !todo.Done);

    /// <summary>
    /// Gets a value indicating whether at least one task is done; the "Purge" actions are disabled otherwise.
    /// </summary>
    public bool HasDone => _todos.Any(todo => todo.Done);

    /// <summary>
    /// Gets a value indicating whether a suggestion is on its way.
    /// </summary>
    [State]
    public partial bool Thinking { get; private set; }

    /// <summary>
    /// Adds a task.
    /// </summary>
    /// <param name="title">The title of the task; a blank title adds nothing.</param>
    /// <returns>The task added, or <see langword="null"/> if the title is blank.</returns>
    public Todo? Add(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return null;

        Todo todo = new(title.Trim());
        _todos.Add(todo);
        return todo;
    }

    /// <summary>
    /// Removes a task.
    /// </summary>
    /// <param name="todo">The task to remove.</param>
    public void Remove(Todo todo) => _todos.Remove(todo);

    /// <summary>
    /// Removes the completed tasks.
    /// </summary>
    public void Purge() => _todos.RemoveAll(todo => todo.Done);

    /// <summary>
    /// Adds a suggested task after a simulated network call.
    /// </summary>
    /// <remarks>
    /// An asynchronous action: the interface updates before and after the await, with nothing more to do. An exception
    /// here would be reported by the host, without closing the application. Given to a button or a menu item, the method
    /// receives the token of the window: the call stops when the window closes.
    /// </remarks>
    /// <param name="cancellation">The token that stops the call.</param>
    /// <returns>A task that completes when the suggestion is added.</returns>
    public async Task SuggestAsync(CancellationToken cancellation = default)
    {
        Thinking = true;
        try
        {
            await Task.Delay(s_thinkingTime, cancellation);
            _todos.Add(new(s_ideas[Random.Shared.Next(s_ideas.Length)]));
        }
        finally
        {
            Thinking = false;
        }
    }
}
