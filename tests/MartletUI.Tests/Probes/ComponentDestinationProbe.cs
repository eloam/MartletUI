// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack whose screens are components created once per entry, beside a counter of its own.
/// </summary>
public sealed partial class ComponentDestinationProbe : Component
{
    public StateList<int> Path { get; } = [];

    public NavigationLog Log { get; } = new();

    public List<EditorScreen> Created { get; } = [];

    public CounterProbe Sibling { get; } = new("s");

    [State] public partial int Counter { get; set; }

    // Read by the creation of a screen only.
    [State] public partial string Prefix { get; set; } = "";

    public override View Body => VStack(
        Text($"Counter {Counter}"),
        Sibling,
        NavigationStack(Path, Text("Home"), Screen));

    private EditorScreen Screen(int id)
    {
        var screen = new EditorScreen(id, Prefix, Log);
        Created.Add(screen);
        return screen;
    }
}
