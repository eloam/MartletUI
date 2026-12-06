// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A header above a list of items, each row a check box and its title (a text, or a field), which records the
/// lifecycles of its rows.
/// </summary>
/// <param name="count">The number of items.</param>
/// <param name="fields">Whether the titles are fields rather than texts.</param>
/// <param name="failing">The identifier of the item whose row throws, if any.</param>
public sealed partial class LazyListProbe(int count, bool fields = false, int? failing = null) : Component
{
    public StateList<ListItem> Items { get; } = [.. Enumerable.Range(0, count).Select(i => new ListItem(i))];

    [State] public partial bool ShowList { get; set; } = true;

    public List<int> Appeared { get; } = [];

    public List<int> Disappeared { get; } = [];

    public List<int> Cancelled { get; } = [];

    public override View Body => VStack(Text("Header"), ShowList ? List(Items, Row, item => item.Id) : null);

    private View Row(ListItem item)
    {
        if (item.Id == failing)
            throw new InvalidOperationException("The row failed.");

        View content = fields
            ? HStack(Checkbox(item.Bind.Done), TextField(item.Bind.Title))
            : HStack(Checkbox(item.Bind.Done), Text(item.Title));
        return content
            .OnAppear(() => Appeared.Add(item.Id))
            .OnDisappear(() => Disappeared.Add(item.Id))
            .Task(async cancellation =>
            {
                try
                {
                    await Task.Delay(Timeout.Infinite, cancellation);
                }
                finally
                {
                    Cancelled.Add(item.Id);
                }
            });
    }
}
