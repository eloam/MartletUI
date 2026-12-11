// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A component shown in a button, which displays its state.
/// </summary>
public sealed partial class LabelProbe : Component
{
    [State] public partial int Count { get; set; }

    public override View Body => Text($"Count {Count}");
}
