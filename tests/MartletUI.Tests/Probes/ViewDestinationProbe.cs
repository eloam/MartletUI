// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack whose screens are drawn by a function that returns a view, above a home screen that scrolls,
/// has a button, and can gain a view while it is covered.
/// </summary>
public sealed partial class ViewDestinationProbe : Component
{
    // Enough rows to scroll several windows.
    private const int Rows = 200;

    public StateList<TaskItem> Path { get; } = [];

    public NavigationLog Log { get; } = new();

    public int BodyRuns { get; private set; }

    [State] public partial int Counter { get; set; }

    [State] public partial bool ShowExtra { get; set; }

    public override View Body
    {
        get
        {
            BodyRuns++;
            return NavigationStack(Path, Home(), Detail);
        }
    }

    private View Home() =>
        VStack(
                Text($"Home {Counter}"),
                ShowExtra ? Text("Extra").OnAppear(() => Log.Add("appear extra")) : null,
                ScrollView(ForEach(Enumerable.Range(0, Rows), i => Text($"Row {i}"))).Height(100),
                Button("Open", () => Path.Add(new TaskItem("opened"))))
            .OnAppear(() => Log.Add("appear home"))
            .OnDisappear(() => Log.Add("disappear home"));

    private View Detail(TaskItem task) =>
        Text($"{task.Title}: {(task.Done ? "done" : "open")}")
            .OnAppear(() => Log.Add($"appear {task.Title}"))
            .OnDisappear(() => Log.Add($"disappear {task.Title}"));
}
