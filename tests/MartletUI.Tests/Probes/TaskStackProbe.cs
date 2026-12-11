// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using TodoDemo.Tasks;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack of tasks, whose home screen and whose screen of a task both have a text field.
/// </summary>
public sealed partial class TaskStackProbe : Component
{
    public StateList<Todo> Path { get; } = [];

    [State] public partial string Draft { get; set; } = "";

    public override View Body => NavigationStack(
        Path,
        VStack(Text("Home"), TextField(Bind.Draft)),
        todo => VStack(Text($"Detail {todo.Title}"), TextField(todo.Bind.Title)));
}
