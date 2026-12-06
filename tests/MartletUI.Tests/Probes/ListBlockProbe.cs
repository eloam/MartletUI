// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A list written as a block: a title, a row shown on demand, numbered rows, and two rows whose keys may collide.
/// </summary>
public sealed partial class ListBlockProbe : Component
{
    [State] public partial bool ShowExtra { get; set; }

    [State] public partial bool SameKeys { get; set; }

    public override View Body => List(() =>
    {
        Text("title");
        if (ShowExtra)
            Text("extra");
        ForEach(Enumerable.Range(1, 3), i => Text($"line {i}"));
        Text("first").Key("a");
        Text("second").Key(SameKeys ? "a" : "b");
    });
}
