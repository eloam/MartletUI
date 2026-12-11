// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using MartletUI.Runtime;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// <c>List</c>: rows that scroll, built only while they are in view (window of 400 × 300).
/// </summary>
public class ListTests
{
    private const double WindowWidth = 400;
    private const double WindowHeight = 300;
    private const int ManyItems = 10_000;
    private const string ItemPrefix = "Item ";

    // A window shows a few dozen rows at most, whatever the number of items.
    private const int MaxRowsInView = 40;

    // The rows of a list with a field every few rows.
    private const int RowsPerField = 4;

    private static readonly int[] s_numbers = [.. Enumerable.Range(0, ManyItems)];

    // Bars that stay at their full thickness beside the content.
    private static readonly Theme s_fixedBars = Theme.Light.Named("Fixed bars")
        .WithScrollBar(bars => bars with { AutoHide = false });

    [AvaloniaFact]
    public void Only_the_rows_in_view_are_built()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);

        Assert.InRange(RealizedRows(t), 1, MaxRowsInView);
        Assert.True(t.HasText("Item 0"));
        Assert.False(t.HasText("Item 500"));
        Assert.InRange(t.Stats.Scopes, 2, MaxRowsInView + 1);
    }

    [AvaloniaFact]
    public void The_list_fills_the_height_left_below_a_header()
    {
        using var t = new MartletTestHost(new LazyListProbe(ManyItems));

        Rect bounds = t.BoundsOf(ListIn(t));
        Assert.Equal(t.BoundsOf(t.TextShowing("Header")).Bottom + Theme.Light.Spacing, bounds.Y);
        Assert.Equal(WindowHeight, bounds.Bottom);
        Assert.True(ScrollerOf(t).Extent.Height > 100 * ScrollerOf(t).Viewport.Height);
    }

    [AvaloniaFact]
    public void Scrolling_builds_the_rows_that_come_into_view_and_releases_the_others()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);

        ScrollTo(t, ScrollerOf(t).Extent.Height / 2);

        Assert.False(t.HasText("Item 0"));
        Assert.True(ShownItems(t).Min() > ManyItems / 3);
        Assert.InRange(RealizedRows(t), 1, MaxRowsInView);
        Assert.Contains(0, probe.Disappeared);
        Assert.Contains(0, probe.Cancelled);
        Assert.Equal(RealizedRows(t), probe.Appeared.Count - probe.Disappeared.Count);
        Assert.InRange(t.Stats.Scopes, 2, MaxRowsInView + 1);
    }

    [AvaloniaFact]
    public void A_change_to_an_item_re_evaluates_its_row_only()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);

        probe.Items[1].Title = "Changed";
        t.Settle();

        Assert.True(t.HasText("Changed"));
        Assert.Equal(1, t.Stats.Evaluated);
    }

    [AvaloniaFact]
    public void A_row_that_scrolled_into_view_follows_the_state_of_its_item()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        ScrollTo(t, ScrollerOf(t).Extent.Height / 2);
        int shown = ShownItems(t).Max();

        probe.Items[shown].Title = "Changed";
        t.Settle();

        Assert.True(t.HasText("Changed"));
        Assert.Equal(1, t.Stats.Evaluated);
    }

    [AvaloniaFact]
    public void A_row_realized_during_an_update_is_a_root_of_its_own()
    {
        var probe = new LayoutDuringUpdateProbe();
        using var t = new MartletTestHost(probe);
        probe.ShowList = true;
        SettleRows(t);
        Assert.True(t.HasText("Item 0"));
        int updates = probe.NativeUpdates;

        // Built after the tree rather than inside the scope being reconciled, the row is not part of the content of the
        // window: a change to its item visits the row only.
        probe.Items[0].Title = "Changed";
        t.Settle();

        Assert.True(t.HasText("Changed"));
        Assert.Equal(updates, probe.NativeUpdates);
    }

    [AvaloniaFact]
    public void A_row_inserted_above_keeps_the_controls_of_the_rows_below()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        TextBlock second = t.TextShowing("Item 1");

        probe.Items.Insert(0, new ListItem(-1));
        SettleRows(t);

        Assert.True(t.HasText("Item -1"));
        Assert.Same(second, t.TextShowing("Item 1"));
        Assert.True(t.BoundsOf(t.TextShowing("Item -1")).Y < t.BoundsOf(t.TextShowing("Item 0")).Y);
    }

    [AvaloniaFact]
    public void A_row_moved_to_the_top_keeps_the_controls_of_the_others_and_a_reversed_list_shows_its_new_order()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        TextBlock first = t.TextShowing("Item 0");

        probe.Items.Move(ManyItems - 1, 0);
        SettleRows(t);

        Assert.Same(first, t.TextShowing("Item 0"));
        Assert.True(t.BoundsOf(t.TextShowing($"Item {ManyItems - 1}")).Y < t.BoundsOf(first).Y);

        ListItem[] reversed = [.. probe.Items.Reverse()];
        probe.Items.Clear();
        probe.Items.AddRange(reversed);
        SettleRows(t);

        Assert.True(t.BoundsOf(t.TextShowing($"Item {ManyItems - 2}")).Y < t.BoundsOf(t.TextShowing($"Item {ManyItems - 3}")).Y);
        Assert.False(t.HasText("Item 0"));
    }

    [AvaloniaFact]
    public void A_focused_field_keeps_its_row_and_the_focus_when_it_scrolls_away()
    {
        var probe = new LazyListProbe(ManyItems, fields: true);
        using var t = new MartletTestHost(probe);
        TextBox first = t.Controls.OfType<TextBox>().First(box => box.Text == "Item 0");
        t.Click(first);
        Assert.True(first.IsFocused);

        ScrollTo(t, ScrollerOf(t).Extent.Height / 2);

        // Without the workaround of MartletList, the row was recycled and the field lost the focus.
        Assert.True(first.IsFocused);
        Assert.DoesNotContain(0, probe.Disappeared);
        t.Type("!");
        Assert.Contains("!", probe.Items[0].Title, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void A_focused_field_in_a_list_in_a_row_keeps_the_row_of_the_outer_list_when_it_scrolls_away()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(ForEach(
            Enumerable.Range(0, ManyItems),
            group => List(Primitives.Axis.Horizontal, TextField($"{group}", onChange: null))))));
        MartletList outer = t.Controls.OfType<MartletList>().First();
        MartletScrollView scroller = outer.GetVisualDescendants().OfType<MartletScrollView>().First();
        TextBox first = t.Controls.OfType<TextBox>().First(box => box.Text == "0");
        t.Click(first);

        scroller.Offset = new Vector(0, scroller.Extent.Height / 2);
        SettleRows(t);

        // The outer list kept the row of the inner list, not its own row that holds it.
        Assert.True(first.IsFocused);
    }

    [AvaloniaFact]
    public void Tab_and_shift_tab_move_the_focus_through_the_rows_out_of_view_and_bring_them_into_view()
    {
        var probe = new LazyListProbe(ManyItems, fields: true);
        using var t = new MartletTestHost(probe);
        t.Click(FieldOf(t, 0));

        // Each row has a check box and a field: Tab stops twice per row, past the rows in view.
        PressTab(t, 2 * MaxRowsInView);

        Assert.True(FieldOf(t, MaxRowsInView).IsFocused);
        AssertInView(t, FieldOf(t, MaxRowsInView));

        PressTab(t, 2 * MaxRowsInView, RawInputModifiers.Shift);

        Assert.True(FieldOf(t, 0).IsFocused);
        AssertInView(t, FieldOf(t, 0));
    }

    [AvaloniaFact]
    public void Tab_skips_the_rows_without_a_control_to_focus()
    {
        // A field every few rows, the others texts: the rows in view end long before the last field reached.
        using var t = new MartletTestHost(new ViewProbe(() => List(ForEach(
            Enumerable.Range(0, ManyItems),
            item => item % RowsPerField == 0 ? TextField($"{ItemPrefix}{item}", onChange: null) : Text($"{item}")))));
        t.Click(FieldOf(t, 0));

        PressTab(t, MaxRowsInView);

        Assert.True(FieldOf(t, MaxRowsInView * RowsPerField).IsFocused);
        AssertInView(t, FieldOf(t, MaxRowsInView * RowsPerField));
    }

    [AvaloniaFact]
    public void Tab_from_the_last_row_with_a_control_leaves_the_list_without_building_every_row_after_it()
    {
        int built = 0;
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            List(ForEach(Enumerable.Range(0, ManyItems), item =>
            {
                built++;
                return item == 0 ? TextField($"{ItemPrefix}{item}", onChange: null) : Text($"{item}");
            })),
            Button("After", () => { }))));
        t.Click(FieldOf(t, 0));
        int builtBefore = built;

        PressTab(t, 1);

        Assert.True(t.ButtonLabeled("After").IsFocused);
        Assert.InRange(built - builtBefore, 0, MaxRowsInView);
    }

    [AvaloniaFact]
    public void The_arrows_leave_the_list_where_it_is()
    {
        var probe = new LazyListProbe(ManyItems, fields: true);
        using var t = new MartletTestHost(probe);
        CheckBox check = t.Controls.OfType<CheckBox>().First();
        check.Focus();

        t.Press(Key.Down, PhysicalKey.ArrowDown);

        // The rows do not take the focus: the items control looked for one that does down to the end of the list.
        Assert.Equal(0, ScrollerOf(t).Offset.Y);
        Assert.True(check.IsFocused);
    }

    [AvaloniaFact]
    public void An_error_in_a_row_stays_in_that_row()
    {
        var probe = new LazyListProbe(100, failing: 2);
        using var t = new MartletTestHost(probe);

        Assert.True(t.HasText("Item 1"));
        Assert.True(t.HasText("Item 3"));
        Assert.False(t.HasText("Item 2"));
        Assert.NotEmpty(t.Errors);
    }

    [AvaloniaFact]
    public void Rows_with_the_same_key_keep_the_previous_rows()
    {
        var probe = new ListBlockProbe();
        using var t = new MartletTestHost(probe);

        probe.SameKeys = true;
        t.Settle();

        Assert.Contains(t.Errors, error => error.Message.Contains("'a'", StringComparison.Ordinal));
        Assert.True(t.HasText("first"));
        Assert.True(t.HasText("second"));
    }

    [AvaloniaFact]
    public void Removing_the_list_releases_its_rows()
    {
        var probe = new LazyListProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        Assert.NotEmpty(probe.Appeared);

        probe.ShowList = false;
        SettleRows(t);

        Assert.Equal(probe.Appeared.Order(), probe.Disappeared.Order());
        Assert.Equal(probe.Appeared.Order(), probe.Cancelled.Order());
        Assert.Equal(1, t.Stats.Scopes);
    }

    [AvaloniaFact]
    public void A_list_replaced_by_its_error_releases_its_rows()
    {
        var probe = new BrokenListProbe();
        using var t = new MartletTestHost(probe, showErrors: true);
        int realized = RealizedRows(t);

        // The list was applied before the content failed: it must not stay alive with the scope that shows the error.
        probe.Broken = true;
        SettleRows(t);

        Assert.False(t.HasText("Item 0"));
        Assert.Equal(realized, probe.Disappeared.Count);
        Assert.Equal(1, t.Stats.Scopes);
    }

    [AvaloniaFact]
    public void A_block_decides_the_rows_and_the_rows_keep_their_controls()
    {
        var probe = new ListBlockProbe();
        using var t = new MartletTestHost(probe);
        TextBlock title = t.TextShowing("title");
        Assert.False(t.HasText("extra"));

        probe.ShowExtra = true;
        SettleRows(t);

        Assert.Same(title, t.TextShowing("title"));
        Assert.True(t.BoundsOf(t.TextShowing("extra")).Y > t.BoundsOf(title).Y);
        Assert.True(t.BoundsOf(t.TextShowing("line 1")).Y > t.BoundsOf(t.TextShowing("extra")).Y);
    }

    [AvaloniaFact]
    public void Spacing_sets_the_space_between_the_rows_and_none_before_the_first()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(Text("a"), Text("b")).Spacing(20)));

        Assert.Equal(0, t.BoundsOf(t.TextShowing("a")).Y);
        Assert.Equal(t.BoundsOf(t.TextShowing("a")).Bottom + 20, t.BoundsOf(t.TextShowing("b")).Y);
    }

    [AvaloniaFact]
    public void The_rows_are_spaced_by_the_theme_by_default()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(Text("a"), Text("b"))));

        Assert.Equal(t.BoundsOf(t.TextShowing("a")).Bottom + Theme.Light.Spacing, t.BoundsOf(t.TextShowing("b")).Y);
    }

    [AvaloniaFact]
    public void Rows_are_aligned_as_the_children_of_a_stack()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(
            Text("start"),
            Text("wide").FillWidth(),
            Text("end").AlignSelf(Primitives.Align.End))));

        Assert.Equal(0, t.BoundsOf(t.TextShowing("start")).X);
        Assert.Equal(WindowWidth, t.TextShowing("wide").Bounds.Width);
        Assert.Equal(WindowWidth, t.BoundsOf(t.TextShowing("end")).Right, tolerance: 1);
    }

    [AvaloniaFact]
    public void Alignment_centers_the_rows()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(Text("a")).Alignment(Primitives.Align.Center)));

        Rect a = t.BoundsOf(t.TextShowing("a"));
        Assert.Equal(WindowWidth / 2, a.Center.X, tolerance: 1);
    }

    [AvaloniaFact]
    public void A_horizontal_list_places_its_rows_side_by_side_and_takes_their_height()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            List(Primitives.Axis.Horizontal, s_numbers, i => Text($"Item {i}")),
            Text("below"))));

        Rect first = t.BoundsOf(t.TextShowing("Item 0"));
        Rect second = t.BoundsOf(t.TextShowing("Item 1"));
        Assert.Equal(first.Y, second.Y);
        Assert.Equal(first.Right + Theme.Light.Spacing, second.X, tolerance: 1);
        Assert.Equal(WindowWidth, ListIn(t).Bounds.Width);
        Assert.InRange(RealizedRows(t), 1, MaxRowsInView);
        Assert.True(t.BoundsOf(t.TextShowing("below")).Bottom < WindowHeight / 2);
    }

    [AvaloniaTheory]
    [InlineData(Primitives.Axis.Vertical)]
    [InlineData(Primitives.Axis.Horizontal)]
    public void A_short_list_that_grows_fills_the_view(Primitives.Axis axis)
    {
        var items = new StateList<int> { 0 };
        using var t = new MartletTestHost(new ViewProbe(() => List(axis, items, i => Text($"Item {i}"))));

        items.Add(1);
        SettleRows(t);
        Assert.True(t.HasText("Item 1"));

        items.AddRange(Enumerable.Range(2, MaxRowsInView));
        SettleRows(t);
        Assert.True(t.HasText("Item 5"));
    }

    [AvaloniaFact]
    public void A_list_whose_first_row_is_short_fills_the_view()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(
            Primitives.Axis.Horizontal,
            Box().Size(5, 5),
            Box().Size(100, 100),
            Box().Size(100, 100),
            Box().Size(100, 100),
            Box().Size(100, 100))));

        Assert.Equal(5, RealizedRows(t));
    }

    [AvaloniaFact]
    public void A_list_that_changes_axis_shows_its_rows_along_its_new_axis()
    {
        var turned = new LabelProbe();
        using var t = new MartletTestHost(new ViewProbe(() => turned.Count == 0
            ? List(Primitives.Axis.Vertical, Box().Size(30, 100), Box().Size(30, 100)).Height(60)
            : List(Primitives.Axis.Horizontal, Box().Size(100, 20), Box().Size(100, 20)).Height(60)));

        turned.Count = 1;
        SettleRows(t);

        Assert.Equal([0, 108], t.Controls.OfType<RowHost>().Select(row => row.Bounds.X).Order());
    }

    [AvaloniaFact]
    public void A_list_in_a_scroll_view_builds_only_the_rows_in_view()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            ScrollView(Text("Header"), List(s_numbers, i => Text($"Item {i}")), Text("Footer"))));
        MartletScrollView outer = t.Controls.OfType<MartletScrollView>().First();
        Assert.InRange(RealizedRows(t), 1, MaxRowsInView);
        Assert.True(outer.Extent.Height > 100 * outer.Viewport.Height);

        outer.Offset = new Vector(0, outer.Extent.Height / 2);
        SettleRows(t);

        Assert.InRange(RealizedRows(t), 1, MaxRowsInView);
        Assert.False(t.HasText("Item 0"));
        Assert.True(t.BoundsOf(t.TextShowing("Header")).Bottom < 0);
    }

    [AvaloniaFact]
    public void A_list_in_the_row_of_a_list_shows_its_own_rows()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(ForEach(
            Enumerable.Range(0, 100),
            group => List(Primitives.Axis.Horizontal, Enumerable.Range(0, 100), item => Text($"{group}.{item}"))))));

        Assert.True(t.HasText("0.0"));
        Assert.True(t.HasText("1.1"));
        Assert.False(t.HasText("0.99"));
        Assert.False(t.HasText("99.0"));
    }

    [AvaloniaFact]
    public void Rows_inherit_the_text_style_of_the_list()
    {
        using var t = new MartletTestHost(new ViewProbe(() => List(Text("a")).Foreground(ColorRole.Danger)));

        Assert.Equal(Theme.Light.Palette.Danger.ToAvaloniaColor(), t.TextShowing("a").Foreground.ColorOf());
    }

    [AvaloniaFact]
    public void The_scroll_bars_follow_the_theme()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            List(Text("a")),
            List(Text("b")).Theme(s_fixedBars))));

        MartletScrollView[] scrollViews = [.. t.Controls.OfType<MartletScrollView>()];
        Assert.Equal(ScrollBarLook.Of(Theme.Light), scrollViews[0].BarLook);
        Assert.True(scrollViews[0].AllowAutoHide);
        Assert.False(scrollViews[1].AllowAutoHide);
    }

    [AvaloniaFact]
    public void Hot_reload_re_evaluates_the_rows_in_view()
    {
        using var t = new MartletTestHost(new LazyListProbe(ManyItems));
        ScrollTo(t, ScrollerOf(t).Extent.Height / 2);
        int scopes = t.Stats.Scopes;

        HotReload.UpdateApplication(null);
        SettleRows(t);

        Assert.Equal(new UpdateStats(Evaluated: scopes, Reused: 0, Scopes: scopes), t.Stats);
        Assert.Equal(RealizedRows(t), scopes - 1);
    }

    [Fact]
    public void List_and_the_collection_List_of_T_live_side_by_side()
    {
        string[] ids = Snippets.Ids("""
            public sealed class Probe : Component
            {
                private readonly List<int> _numbers = [1, 2, 3];

                public override View Body => VStack(
                    List(_numbers, n => Text($"{n}")),
                    List<int>(_numbers, n => Text($"{n}")));
            }
            """);

        Assert.Empty(ids);
    }

    private static MartletList ListIn(MartletTestHost t) => t.Controls.OfType<MartletList>().Single();

    private static MartletScrollView ScrollerOf(MartletTestHost t) =>
        ListIn(t).GetVisualDescendants().OfType<MartletScrollView>().First();

    private static int RealizedRows(MartletTestHost t) => t.Controls.OfType<RowHost>().Count(host => host.Child is not null);

    // The field of an item whose row is built.
    private static TextBox FieldOf(MartletTestHost t, int item) =>
        t.Controls.OfType<TextBox>().Single(box => box.Text == $"{ItemPrefix}{item}");

    private static void PressTab(MartletTestHost t, int times, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        for (int press = 0; press < times; press++)
        {
            t.Press(Key.Tab, PhysicalKey.Tab, modifiers);
        }
    }

    private static void AssertInView(MartletTestHost t, Control control)
    {
        Rect view = t.BoundsOf(ScrollerOf(t));
        Rect bounds = t.BoundsOf(control);
        Assert.True(bounds.Top >= view.Top && bounds.Bottom <= view.Bottom, $"The control at {bounds} is not in the view at {view}.");
    }

    // The numbers of the items whose titles are shown.
    private static int[] ShownItems(MartletTestHost t) =>
        [.. t.Texts.Select(text => text.Text ?? "").Where(text => text.StartsWith(ItemPrefix, StringComparison.Ordinal))
            .Select(text => int.Parse(text[ItemPrefix.Length..], System.Globalization.CultureInfo.InvariantCulture))];

    // Avalonia realizes the rows that come into view during its layout, after the update; the next update runs their
    // lifecycles.
    private static void SettleRows(MartletTestHost t)
    {
        t.Settle();
        t.Settle();
    }

    private static void ScrollTo(MartletTestHost t, double offset)
    {
        ScrollerOf(t).Offset = new Vector(0, offset);
        SettleRows(t);
    }
}
