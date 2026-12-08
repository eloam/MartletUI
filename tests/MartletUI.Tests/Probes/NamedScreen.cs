// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A screen component whose <c>Body</c> returns a group named by a state of its own.
/// </summary>
/// <param name="id">The item of the path that the screen shows.</param>
public sealed partial class NamedScreen(int id) : Component
{
    [State] public partial string Name { get; set; } = $"Screen {id}";

    public override View Body => Group(Text($"Content {id}"), Text("More")).NavigationTitle(Name);
}
