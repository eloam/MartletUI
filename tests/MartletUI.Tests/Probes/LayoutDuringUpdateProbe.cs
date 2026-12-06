// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.State;
using MartletUI.Views;
using static MartletUI.AvaloniaViews;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A list shown on demand, next to a native control whose update lays out the window: Avalonia realizes the rows of the
/// list during the update.
/// </summary>
public sealed partial class LayoutDuringUpdateProbe : Component
{
    [State] public partial bool ShowList { get; set; }

    public StateList<ListItem> Items { get; } = [.. Enumerable.Range(0, 100).Select(i => new ListItem(i))];

    public int NativeUpdates { get; private set; }

    public override View Body => VStack(
        VStack(ShowList ? List(Items, item => Text(item.Title), item => item.Id) : null),
        Native(() => new Border(), border =>
        {
            NativeUpdates++;
            if (ShowList)
                TopLevel.GetTopLevel(border)?.UpdateLayout();
        }));
}
