// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.


using MartletUI.State;
using MartletUI.Views;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A root component that returns another component, a counter, zoomed by its own state.
/// </summary>
public sealed partial class ZoomedComponentProbe : Component
{
    private readonly CounterProbe _counter = new();

    [State] public partial double Zoom { get; set; } = 1;

    public override View Body => _counter.Zoom(Bind.Zoom);
}
