// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack below a drawn menu bar, whose item may declare the back key of the platform as its shortcut.
/// </summary>
/// <param name="declaresBack">A value indicating whether the menu item declares Alt+← as its shortcut.</param>
public sealed partial class BackMenuProbe(bool declaresBack) : Component
{
    public StateList<string> Path { get; } = [];

    [State] public partial int MenuRuns { get; set; }

    public override View Body => VStack(
        MenuBar(Menu("&Go", Previous())),
        NavigationStack(Path, Text("home"), Text));

    private MenuItemView Previous()
    {
        MenuItemView item = MenuItem("&Previous", () => MenuRuns++);
        return declaresBack ? item.Shortcut("Alt+Left") : item;
    }
}
