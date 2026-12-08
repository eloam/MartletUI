// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack whose home screen is a list of rows that record their lifecycles.
/// </summary>
public sealed class CoveredListProbe : Component
{
    public StateList<string> Items { get; } = ["a", "b", "c"];

    public StateList<int> Path { get; } = [];

    public NavigationLog Log { get; } = new();

    public override View Body => NavigationStack(Path, List(Items, Row), id => Text($"Screen {id}"));

    private View Row(string item) =>
        Text(item).OnAppear(() => Log.Add($"appear {item}")).OnDisappear(() => Log.Add($"disappear {item}"));
}
