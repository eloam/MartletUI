// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Tasks;

/// <summary>
/// Represents the screen of a task, pushed on the task list: its title, whether it is done, and a way to delete it.
/// </summary>
/// <remarks>
/// The screen is created once, when the task is pushed on the path of the navigation stack, and released when it leaves
/// it. Its state belongs to the task: editing the title here renames the task in the list below, and in the bar.
/// </remarks>
/// <param name="todo">The task shown.</param>
/// <param name="store">The tasks of the application.</param>
/// <param name="path">The path of the navigation stack, which deleting the task leaves.</param>
public sealed class TaskScreen(Todo todo, TaskStore store, StateList<Todo> path) : Component
{
    /// <inheritdoc/>
    public override View Body =>
        VStack(
                TextField(todo.Bind.Title, "Title"),
                Checkbox(todo.Bind.Done, "Done"),
                Spacer(),
                HStack(Spacer(), Button("Delete", Delete).Style(ButtonStyle.Danger)))
            .Spacing(12)
            .Padding(24)
            // The bar of the stack shows the title as it is typed.
            .NavigationTitle(todo.Title);

    private void Delete()
    {
        path.Remove(todo);
        store.Remove(todo);
    }
}
