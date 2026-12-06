// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A list of items keyed by their identifiers, whose scroll position is bound to a state, with a button that adds an
/// item and scrolls to it; the list can have a header keyed by a text, and stand in a scroll view under a header.
/// </summary>
/// <param name="count">The number of items.</param>
/// <param name="anchor">The anchor of the scroll position.</param>
/// <param name="header">Whether the list has a header row, keyed by a text.</param>
/// <param name="inScrollView">Whether the list stands in a scroll view, under a header.</param>
/// <param name="tallFrom">The identifier from which every other row is taller than the others.</param>
public sealed partial class ScrollPositionProbe(
    int count, Align anchor = Align.Start, bool header = false, bool inScrollView = false, int tallFrom = int.MaxValue) : Component
{
    private const float TallRow = 80;

    public StateList<ListItem> Items { get; } = [.. Enumerable.Range(0, count).Select(i => new ListItem(i))];

    [State] public partial int? Position { get; set; }

    [State] public partial bool Bound { get; set; } = true;

    /// <summary>
    /// Gets the number of times the view was computed.
    /// </summary>
    public int Evaluations { get; private set; }

    public override View Body
    {
        get
        {
            Evaluations++;
            ListView list = header
                ? List(Text("Header").Key("header"), ForEach(Items, Row, item => item.Id))
                : List(Items, Row, item => item.Id);
            if (Bound)
                list = list.ScrollPosition(Bind.Position, anchor);

            return inScrollView
                ? ScrollView(Button("Add", Add), Text("Above the list"), list)
                : VStack(Button("Add", Add), list);
        }
    }

    private View Row(ListItem item) =>
        item.Id >= tallFrom && item.Id % 2 == 0 ? Text(item.Title).Height(TallRow) : Text(item.Title);

    private void Add()
    {
        var item = new ListItem(Items.Count);
        Items.Add(item);
        Position = item.Id;
    }
}
