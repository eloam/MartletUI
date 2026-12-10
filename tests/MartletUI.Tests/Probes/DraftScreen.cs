// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A screen with a draft of its own, which goes back by itself.
/// </summary>
/// <param name="name">The value pushed.</param>
public sealed partial class DraftScreen(string name) : Component
{
    [State] public partial string Draft { get; set; } = "";

    public override View Body => VStack(
        Text($"Draft {name}: {Draft}"),
        TextField(Bind.Draft),
        Button("Close draft", () => Navigation.Back()));
}
