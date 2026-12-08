// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack whose screens each hold a navigation stack with a path of their own.
/// </summary>
public sealed class NestedPathsProbe : Component
{
    private readonly Dictionary<string, StateList<string>> _inner = [];

    public StateList<string> Outer { get; } = [];

    public StateList<string> InnerOf(string section)
    {
        if (!_inner.TryGetValue(section, out StateList<string>? path))
        {
            path = [];
            _inner[section] = path;
        }

        return path;
    }

    public override View Body => NavigationStack(Outer, Text("home"), Section);

    private NavigationStackView Section(string name) =>
        NavigationStack(InnerOf(name), Text($"{name} root"), item => Text($"{name} {item}"));
}
