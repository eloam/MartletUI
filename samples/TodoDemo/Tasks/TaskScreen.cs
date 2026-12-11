// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Tasks;

/// <summary>
/// Represents the screen of a task, pushed on the task list: its title, whether it is done, and a way to delete it.
/// </summary>
/// <remarks>
/// The screen is created once, when the task is pushed on the navigation stack, and released when it leaves it. Its state
/// belongs to the task: editing the title here renames the task in the list below, and in the toolbar.
/// </remarks>
/// <param name="todo">The task shown.</param>
/// <param name="store">The tasks of the application.</param>
public sealed class TaskScreen(Todo todo, TaskStore store) : Component
{
    /// <inheritdoc/>
    public override View Body =>
        VStack(
                // The header is a view of the screen, like any other; the theme gives it its look.
                Toolbar(
                        Button("‹ Tasks", Navigation.Back).Style(ButtonStyle.Ghost),
                        Spacer(),
                        Button("Delete", Delete).Style(ButtonStyle.Danger))
                    .Title(todo.Title),
                VStack(
                        TextField(todo.Bind.Title, "Title"),
                        Checkbox(todo.Bind.Done, "Done"))
                    .Spacing(12)
                    .Padding(24)
                    .Grow())
            .Spacing(0);

    // Goes back first: the screen leaves the stack, then the task leaves the list.
    private void Delete()
    {
        Navigation.Back();
        store.Remove(todo);
    }
}
