// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// <c>.ScrollPosition(…)</c>: the key of the row at an anchor, written by scrolling and read to scroll (window of
/// 400 × 300).
/// </summary>
public class ScrollPositionTests
{
    private const int ManyItems = 1000;
    private const int Sections = 50;
    private const string ItemPrefix = "Item ";

    // The rounding of the layout, in pixels.
    private const double Tolerance = 1;

    // A sliver of a row, less than half a pixel.
    private const double SubPixel = 0.25;

    [AvaloniaFact]
    public void The_first_row_in_view_is_written_when_the_list_appears_and_scrolls()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);

        Assert.Equal(0, probe.Position);

        ScrollBy(t, ListViewer(t), ListViewer(t).Extent.Height / 2);

        Assert.Equal(FirstShown(t, ListViewer(t)), probe.Position);
        Assert.InRange(probe.Position!.Value, ManyItems / 3, ManyItems - 1);
    }

    [AvaloniaFact]
    public void Scrolling_writes_the_key_without_computing_the_view_again()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        int evaluations = probe.Evaluations;

        ScrollBy(t, ListViewer(t), ListViewer(t).Viewport.Height * 3);

        Assert.NotEqual(0, probe.Position);
        Assert.Equal(evaluations, probe.Evaluations);
    }

    [AvaloniaFact]
    public void Setting_the_key_scrolls_its_row_out_of_view_to_the_top()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        int evaluations = probe.Evaluations;

        probe.Position = 500;
        SettleRows(t);

        Assert.Equal(t.BoundsOf(ListViewer(t)).Top, t.BoundsOf(t.TextShowing("Item 500")).Top, Tolerance);
        Assert.Equal(500, probe.Position);
        Assert.Equal(evaluations, probe.Evaluations);
    }

    [AvaloniaFact]
    public void A_key_set_before_the_list_appears_scrolls_it_at_once()
    {
        var probe = new ScrollPositionProbe(ManyItems) { Position = 300 };
        using var t = new MartletTestHost(probe);
        SettleRows(t);

        Assert.Equal(t.BoundsOf(ListViewer(t)).Top, t.BoundsOf(t.TextShowing("Item 300")).Top, Tolerance);
        Assert.Equal(300, probe.Position);
    }

    [AvaloniaFact]
    public void An_action_that_adds_a_row_and_sets_its_key_scrolls_it_to_the_end()
    {
        var probe = new ScrollPositionProbe(ManyItems, Primitives.Align.End);
        using var t = new MartletTestHost(probe);

        t.ClickButton("Add");
        SettleRows(t);

        string added = string.Create(CultureInfo.InvariantCulture, $"{ItemPrefix}{ManyItems}");
        Assert.Equal(t.BoundsOf(ListViewer(t)).Bottom, t.BoundsOf(t.TextShowing(added)).Bottom, Tolerance);
        Assert.Equal(ManyItems, probe.Position);
    }

    [AvaloniaFact]
    public void The_center_anchor_centers_the_row_and_reads_the_row_at_the_center()
    {
        var probe = new ScrollPositionProbe(ManyItems, Primitives.Align.Center);
        using var t = new MartletTestHost(probe);

        probe.Position = 500;
        SettleRows(t);

        Assert.Equal(t.BoundsOf(ListViewer(t)).Center.Y, t.BoundsOf(t.TextShowing("Item 500")).Center.Y, Tolerance);
        Assert.Equal(500, probe.Position);
    }

    [AvaloniaFact]
    public void The_end_anchor_reads_the_last_row_in_view()
    {
        var probe = new ScrollPositionProbe(ManyItems, Primitives.Align.End);
        using var t = new MartletTestHost(probe);

        ScrollBy(t, ListViewer(t), ListViewer(t).Extent.Height / 2);

        Assert.Equal(LastShown(t, ListViewer(t)), probe.Position);
    }

    [AvaloniaFact]
    public void A_row_near_the_end_goes_as_far_as_the_list_allows()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);

        probe.Position = ManyItems - 1;
        SettleRows(t);

        // The last row cannot reach the top: the list stops at its end, and the binding names the first row in view.
        ScrollViewer viewer = ListViewer(t);
        Assert.Equal(viewer.Extent.Height - viewer.Viewport.Height, viewer.Offset.Y, Tolerance);
        Assert.True(t.HasText($"{ItemPrefix}{ManyItems - 1}"));
        Assert.Equal(FirstShown(t, viewer), probe.Position);
    }

    [AvaloniaFact]
    public void A_key_that_no_row_has_is_ignored_and_the_binding_names_the_first_row_in_view_again()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        ScrollBy(t, ListViewer(t), ListViewer(t).Extent.Height / 2);
        double offset = ListViewer(t).Offset.Y;
        int? first = probe.Position;

        // Without a layout of its own: nothing else moves, and the binding must still name the row in view.
        probe.Position = -1;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(offset, ListViewer(t).Offset.Y);
        Assert.Equal(first, probe.Position);
    }

    [AvaloniaFact]
    public void A_key_set_while_the_list_scrolls_wins_over_the_row_that_scrolling_reached()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        ScrollViewer viewer = ListViewer(t);

        // The user scrolls: the layout queues the key of the new first row...
        viewer.Offset = new Vector(0, viewer.Viewport.Height * 3);
        t.Window.UpdateLayout();
        // ...and code outside an action sets another key before that key is written.
        probe.Position = 500;
        SettleRows(t);

        Assert.Equal(t.BoundsOf(viewer).Top, t.BoundsOf(t.TextShowing("Item 500")).Top, Tolerance);
        Assert.Equal(500, probe.Position);
    }

    [AvaloniaTheory]
    [InlineData(Primitives.Align.Start)]
    [InlineData(Primitives.Align.Center)]
    [InlineData(Primitives.Align.End)]
    public void A_row_far_from_the_rows_measured_reaches_the_anchor_although_the_rows_differ_in_height(Primitives.Align anchor)
    {
        // The list estimates the place of a row out of view from the rows measured so far; half the rows after 100 are
        // taller. The rows are reached forward, then back.
        var probe = new ScrollPositionProbe(ManyItems, anchor, tallFrom: 100);
        using var t = new MartletTestHost(probe);

        foreach (int key in (int[])[500, 120, 900])
        {
            probe.Position = key;
            SettleRows(t);

            Rect viewer = t.BoundsOf(ListViewer(t));
            Rect row = t.BoundsOf(t.TextShowing($"{ItemPrefix}{key}"));
            double expected = anchor switch
            {
                Primitives.Align.Start => viewer.Top,
                Primitives.Align.Center => viewer.Center.Y - (row.Height / 2),
                _ => viewer.Bottom - row.Height,
            };
            Assert.Equal(expected, row.Top, Tolerance);
            Assert.Equal(key, probe.Position);
        }
    }

    [AvaloniaFact]
    public void A_key_set_before_the_user_scrolls_wins_over_the_row_that_scrolling_reached()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        ScrollViewer viewer = ListViewer(t);

        // Code outside an action sets a key, whose read is queued...
        probe.Position = 500;
        // ...then the user scrolls before that read: the layout queues the key of the new first row after it.
        viewer.Offset = new Vector(0, viewer.Viewport.Height * 3);
        t.Window.UpdateLayout();
        SettleRows(t);

        Assert.Equal(t.BoundsOf(viewer).Top, t.BoundsOf(t.TextShowing("Item 500")).Top, Tolerance);
        Assert.Equal(500, probe.Position);
    }

    [AvaloniaFact]
    public void A_key_set_while_the_list_is_hidden_scrolls_it_once_it_shows()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);
        MartletList list = t.Controls.OfType<MartletList>().Single();
        list.IsVisible = false;
        SettleRows(t);

        // A hidden list has no row in view: the binding keeps its key.
        Assert.Equal(0, probe.Position);

        probe.Position = 500;
        SettleRows(t);
        list.IsVisible = true;
        SettleRows(t);

        Assert.Equal(t.BoundsOf(ListViewer(t)).Top, t.BoundsOf(t.TextShowing("Item 500")).Top, Tolerance);
        Assert.Equal(500, probe.Position);
    }

    [AvaloniaFact]
    public void A_child_that_shows_less_than_half_a_pixel_is_not_counted()
    {
        var probe = new SectionsProbe(Sections);
        using var t = new MartletTestHost(probe);
        ScrollViewer viewer = OuterViewer(t);
        probe.Section = "Section 10";
        SettleRows(t);

        // A quarter of a pixel of the body of section 9 lies above the space before section 10; the scroll view puts its
        // content on whole pixels, so that quarter does not show.
        ScrollBy(t, viewer, -(Theme.Light.Spacing + SubPixel));

        Assert.Equal("Section 10", probe.Section);
    }

    [Fact]
    public void A_keyed_row_keeps_its_key_as_given_without_a_modifier_wrapper()
    {
        var byFunction = (ScopeView)ForEach([1, 2], number => Text("A"), number => number).Children[0];
        var byIdentifier = (ScopeView)ForEach([new Identified(7)], item => Text("A")).Children[0];

        Assert.Equal(1, byFunction.ItemKey);
        Assert.Equal(7, byIdentifier.ItemKey);
        Assert.Null(byFunction.ModifierWrapper());
        Assert.Null(byIdentifier.ModifierWrapper());
    }

    [AvaloniaFact]
    public void Rows_whose_keys_are_of_another_type_are_not_counted()
    {
        // The header is keyed by a text; the binding holds the identifiers of the items.
        var probe = new ScrollPositionProbe(ManyItems, header: true);
        using var t = new MartletTestHost(probe);

        Assert.True(t.HasText("Header"));
        Assert.Equal(0, probe.Position);
    }

    [AvaloniaFact]
    public void A_list_without_a_scroll_position_no_longer_writes_the_state()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        using var t = new MartletTestHost(probe);

        probe.Bound = false;
        t.Settle();
        ScrollBy(t, ListViewer(t), ListViewer(t).Extent.Height / 2);

        Assert.Equal(0, probe.Position);
    }

    [AvaloniaFact]
    public void A_window_closed_before_the_row_in_view_is_written_leaves_the_state_alone()
    {
        var probe = new ScrollPositionProbe(ManyItems);
        var t = new MartletTestHost(probe);
        ScrollViewer viewer = ListViewer(t);

        // The layout queues the key of the new first row; the window closes before it is written.
        viewer.Offset = new Vector(0, viewer.Viewport.Height * 3);
        t.Window.UpdateLayout();
        t.Dispose();

        Assert.Equal(0, probe.Position);
    }

    [AvaloniaFact]
    public void A_list_in_a_scroll_view_scrolls_the_scroll_view()
    {
        var probe = new ScrollPositionProbe(ManyItems, inScrollView: true);
        using var t = new MartletTestHost(probe);
        ScrollViewer outer = OuterViewer(t);

        probe.Position = 500;
        SettleRows(t);

        Assert.True(outer.Offset.Y > 0);
        Assert.Equal(t.BoundsOf(outer).Top, t.BoundsOf(t.TextShowing("Item 500")).Top, Tolerance);

        ScrollBy(t, outer, outer.Viewport.Height * 2);

        Assert.Equal(FirstShown(t, outer), probe.Position);
    }

    [AvaloniaFact]
    public void A_scroll_view_scrolls_to_the_child_with_a_key_and_reads_the_first_one_in_view()
    {
        var probe = new SectionsProbe(Sections);
        using var t = new MartletTestHost(probe);
        ScrollViewer viewer = OuterViewer(t);

        // The introduction has no key: the first section is the first child that the position names.
        Assert.Equal("Section 0", probe.Section);

        probe.Section = "Section 30";
        SettleRows(t);

        Assert.Equal(t.BoundsOf(viewer).Top, t.BoundsOf(t.TextShowing("Section 30")).Top, Tolerance);
        Assert.Equal("Section 30", probe.Section);

        // A section is in view while its body is, after its title has scrolled away.
        TextBlock body = t.TextShowing("The body of Section 30");
        ScrollBy(t, viewer, t.BoundsOf(body).Top - t.BoundsOf(viewer).Top + 1);

        Assert.Equal("Section 30", probe.Section);
    }

    [Fact]
    public void Stretch_is_not_an_anchor()
    {
        var position = new Binding<int?>(() => null, _ => { });

        Assert.Throws<ArgumentOutOfRangeException>("anchor", () => List(Text("A")).ScrollPosition(position, Primitives.Align.Stretch));
        Assert.Throws<ArgumentOutOfRangeException>("anchor", () => ScrollView(Text("A")).ScrollPosition(position, Primitives.Align.Stretch));
    }

    private sealed record Identified(int Id) : IIdentifiable<int>;

    private static ScrollViewer ListViewer(MartletTestHost t) =>
        t.Controls.OfType<MartletList>().Single().GetVisualDescendants().OfType<MartletScrollView>().First();

    // The scroll view that holds the others.
    private static ScrollViewer OuterViewer(MartletTestHost t) =>
        t.Controls.OfType<MartletScrollView>().First(viewer => !viewer.GetVisualAncestors().OfType<ScrollViewer>().Any());

    // The numbers of the items whose titles show in a scroll viewer, in order.
    private static int[] ShownItems(MartletTestHost t, ScrollViewer viewer)
    {
        Rect bounds = t.BoundsOf(viewer);
        return [.. t.Texts
            .Where(text => text.Text?.StartsWith(ItemPrefix, StringComparison.Ordinal) == true)
            .Where(text => t.BoundsOf(text).Bottom > bounds.Top + Tolerance && t.BoundsOf(text).Top < bounds.Bottom - Tolerance)
            .Select(text => int.Parse(text.Text![ItemPrefix.Length..], CultureInfo.InvariantCulture))
            .Order()];
    }

    private static int FirstShown(MartletTestHost t, ScrollViewer viewer) => ShownItems(t, viewer)[0];

    private static int LastShown(MartletTestHost t, ScrollViewer viewer) => ShownItems(t, viewer)[^1];

    // Avalonia realizes the rows that come into view during its layout; the scroll position is written after it.
    private static void SettleRows(MartletTestHost t)
    {
        t.Settle();
        t.Settle();
        t.Settle();
    }

    private static void ScrollBy(MartletTestHost t, ScrollViewer viewer, double distance)
    {
        viewer.Offset = new Vector(0, viewer.Offset.Y + distance);
        SettleRows(t);
    }
}
