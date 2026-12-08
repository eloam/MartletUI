// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack whose screens hold a navigation stack of their own, every view recording its lifecycle.
/// </summary>
public sealed class NestedStackProbe : Component
{
    public StateList<string> Outer { get; } = [];

    public StateList<string> Inner { get; } = [];

    public NavigationLog Log { get; } = new();

    public override View Body => NavigationStack(Outer, Logged("home"), Section);

    private View Section(string name) =>
        NavigationStack(Inner, Logged($"{name} root"), item => Logged($"{name} {item}"));

    private TextView Logged(string text) =>
        Text(text).OnAppear(() => Log.Add($"appear {text}")).OnDisappear(() => Log.Add($"disappear {text}"));
}
