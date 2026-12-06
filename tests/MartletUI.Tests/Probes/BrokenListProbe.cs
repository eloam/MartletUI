// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A list followed by two texts whose keys collide on demand, which fails the content after the list was applied.
/// </summary>
public sealed partial class BrokenListProbe : Component
{
    [State] public partial bool Broken { get; set; }

    public List<int> Disappeared { get; } = [];

    public override View Body => VStack(
        List(Enumerable.Range(0, 100), i => Text($"Item {i}").OnDisappear(() => Disappeared.Add(i))),
        Text("a").Key("k"),
        Text("b").Key(Broken ? "k" : "j"));
}
