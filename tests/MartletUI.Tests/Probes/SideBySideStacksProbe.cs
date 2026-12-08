// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// Two navigation stacks side by side, each with its own path.
/// </summary>
public sealed class SideBySideStacksProbe : Component
{
    public StateList<string> Left { get; } = [];

    public StateList<string> Right { get; } = [];

    public override View Body => HStack(Side("left", Left).Grow(), Side("right", Right).Grow());

    private static NavigationStackView Side(string name, StateList<string> path) =>
        NavigationStack(path, Button($"{name} home"), item => Button($"{name} {item}"));
}
