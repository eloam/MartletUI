// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// The root screen of a stack, a component with a state of its own and a link that shows it.
/// </summary>
public sealed partial class CountingHome : Component
{
    [State] public partial int Count { get; set; }

    public int BodyRuns { get; private set; }

    public override View Body
    {
        get
        {
            BodyRuns++;
            return VStack(Text($"Home {Count}"), NavigationLink($"Open {Count}", new Route.Item("a")));
        }
    }
}
