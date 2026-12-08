// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack of components: a component at the root, named by its modifier, and screens created once per entry,
/// named by the view that their <c>Body</c> returns.
/// </summary>
public sealed class TitledComponentProbe : Component
{
    private readonly CounterProbe _home = new("home");

    public StateList<int> Path { get; } = [];

    public List<NamedScreen> Created { get; } = [];

    public override View Body => NavigationStack(Path, _home.NavigationTitle("Start"), Screen);

    private NamedScreen Screen(int id)
    {
        var screen = new NamedScreen(id);
        Created.Add(screen);
        return screen;
    }
}
