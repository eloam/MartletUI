// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A scroll view written as a block: a title, a line shown on demand, and numbered lines.
/// </summary>
public sealed partial class ScrollProbe : Component
{
    [State] public partial bool ShowExtra { get; set; }

    [State] public partial int Count { get; set; } = 40;

    public override View Body => ScrollView(() =>
    {
        Text("title");
        if (ShowExtra)
            Text("extra");
        ForEach(Enumerable.Range(1, Count), i => Text($"line {i}"));
    });
}
