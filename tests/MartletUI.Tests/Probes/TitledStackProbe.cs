// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using TodoDemo.Tasks;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack whose screens are named by <c>.NavigationTitle</c>: a home screen whose title can change or go,
/// and the screen of a task, named by the title of the task.
/// </summary>
public sealed partial class TitledStackProbe : Component
{
    public StateList<Todo> Path { get; } = [];

    // Null for a home screen without a title.
    [State] public partial string? RootTitle { get; set; } = "Tasks";

    [State] public partial string Draft { get; set; } = "";

    public override View Body => NavigationStack(Path, Home(), Detail);

    private View Home()
    {
        StackView home = VStack(Text("Home"), TextField(Bind.Draft), Button("Open", () => Path.Add(new Todo("first"))));
        return RootTitle is { } title ? home.NavigationTitle(title) : home;
    }

    private View Detail(Todo todo) => VStack(Text($"Detail {todo.Title}"), TextField(todo.Bind.Title)).NavigationTitle(todo.Title);
}
