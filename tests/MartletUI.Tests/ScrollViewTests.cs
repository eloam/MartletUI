// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// <c>ScrollView</c>: stacked views that scroll when they do not fit (window of 400 × 300).
/// </summary>
public class ScrollViewTests
{
    private const double WindowWidth = 400;
    private const double WindowHeight = 300;

    private static readonly string[] s_lines = [.. Enumerable.Range(1, 50).Select(i => $"line {i}")];

    // Bars that stay at their full thickness beside the content.
    private static readonly Theme s_fixedBars = Theme.Light.Named("Fixed bars")
        .WithScrollBar(bars => bars with { AutoHide = false, Thickness = 12 });

    [AvaloniaFact]
    public void Content_taller_than_the_window_scrolls_to_its_end()
    {
        using var t = new MartletTestHost(new ViewProbe(() => ScrollView(ForEach(s_lines, line => Text(line)))));

        MartletScrollView scroll = t.Controls.OfType<MartletScrollView>().Single();
        Assert.Equal(new Rect(0, 0, WindowWidth, WindowHeight), t.BoundsOf(scroll));
        Assert.Equal(WindowHeight, scroll.Viewport.Height);
        Assert.True(scroll.Extent.Height > WindowHeight);

        scroll.Offset = new Vector(0, scroll.Extent.Height - scroll.Viewport.Height);
        t.Settle();

        Rect last = t.BoundsOf(t.TextShowing("line 50"));
        Assert.Equal(WindowHeight, last.Bottom, tolerance: 1);
        Assert.True(t.BoundsOf(t.TextShowing("line 1")).Bottom < 0);
    }

    [AvaloniaFact]
    public void A_scroll_view_takes_the_height_left_below_a_header()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Text("header"), ScrollView(ForEach(s_lines, line => Text(line))))));

        Rect bounds = t.BoundsOf(t.Controls.OfType<MartletScrollView>().Single());
        Assert.Equal(t.BoundsOf(t.TextShowing("header")).Bottom + Theme.Light.Spacing, bounds.Y);
        Assert.Equal(WindowHeight, bounds.Bottom);
    }

    [AvaloniaFact]
    public void The_content_keeps_its_natural_height_at_the_top()
    {
        using var t = new MartletTestHost(new ViewProbe(() => ScrollView(Text("a"), Spacer(), Text("b"))));

        // As in SwiftUI, the content is not stretched to the height of the viewport: the spacer takes no space.
        Rect a = t.BoundsOf(t.TextShowing("a"));
        Assert.Equal(0, a.Y);
        Assert.Equal(a.Bottom + (2 * Theme.Light.Spacing), t.BoundsOf(t.TextShowing("b")).Y);
    }

    [AvaloniaFact]
    public void Children_fill_the_width_under_bars_that_hide()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            ScrollView(Group(ForEach(s_lines, line => Text(line))), Text("wide").FillWidth())));

        Assert.Equal(WindowWidth, t.TextShowing("wide").Bounds.Width);
        Assert.Equal(2, Grid.GetColumnSpan(t.Controls.OfType<ScrollContentPresenter>().Single()));
    }

    [AvaloniaFact]
    public void Spacing_sets_the_space_between_the_children()
    {
        using var t = new MartletTestHost(new ViewProbe(() => ScrollView(Text("a"), Text("b")).Spacing(20)));

        Assert.Equal(t.BoundsOf(t.TextShowing("a")).Bottom + 20, t.BoundsOf(t.TextShowing("b")).Y);
    }

    [AvaloniaFact]
    public void A_horizontal_scroll_view_places_its_children_side_by_side_and_takes_their_height()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            ScrollView(Primitives.Axis.Horizontal, ForEach(s_lines, line => Text(line))),
            Text("below"))));

        MartletScrollView scroll = t.Controls.OfType<MartletScrollView>().Single();
        Rect first = t.BoundsOf(t.TextShowing("line 1"));
        Rect second = t.BoundsOf(t.TextShowing("line 2"));
        Assert.Equal(first.Y, second.Y);
        Assert.Equal(first.Right + Theme.Light.Spacing, second.X);
        Assert.Equal(WindowWidth, scroll.Bounds.Width);
        Assert.True(scroll.Extent.Width > WindowWidth);
        Assert.Equal(t.BoundsOf(scroll).Bottom + Theme.Light.Spacing, t.BoundsOf(t.TextShowing("below")).Y);
        Assert.True(t.BoundsOf(t.TextShowing("below")).Bottom < WindowHeight / 2);
    }

    [AvaloniaFact]
    public void A_block_decides_the_children_and_the_scroll_view_keeps_its_control_and_its_offset()
    {
        var probe = new ScrollProbe();
        using var t = new MartletTestHost(probe);
        MartletScrollView scroll = t.Controls.OfType<MartletScrollView>().Single();
        scroll.Offset = new Vector(0, 100);
        t.Settle();
        double extent = scroll.Extent.Height;

        probe.Count = 60;
        probe.ShowExtra = true;
        t.Settle();

        Assert.Same(scroll, t.Controls.OfType<MartletScrollView>().Single());
        Assert.True(t.HasText("line 60"));
        Assert.True(t.HasText("extra"));
        Assert.True(scroll.Extent.Height > extent);
        Assert.Equal(100, scroll.Offset.Y);
    }

    [AvaloniaFact]
    public void Bars_that_do_not_hide_take_their_own_space_with_the_thickness_and_colors_of_the_theme()
    {
        using var t = new MartletTestHost(
            new ViewProbe(() => ScrollView(Group(ForEach(s_lines, line => Text(line))), Text("wide").FillWidth())),
            themes: s_fixedBars);

        ScrollBar bar = VerticalBar(t);
        Assert.Equal(new Rect(WindowWidth - 12, 0, 12, WindowHeight), t.BoundsOf(bar));
        Assert.Equal(WindowWidth - 12, t.TextShowing("wide").Bounds.Width);

        // The thumb is drawn at the top of the bar, in the color of the theme.
        Assert.Equal(Theme.Light.Palette.FieldBorder.ToAvaloniaColor(), t.PixelAt(WindowWidth - 6, 12));
    }

    [AvaloniaFact]
    public void The_thumb_takes_the_colors_of_its_state()
    {
        using var t = new MartletTestHost(
            new ViewProbe(() => ScrollView(ForEach(s_lines, line => Text(line)))),
            themes: s_fixedBars);
        Thumb thumb = VerticalBar(t).GetVisualDescendants().OfType<Thumb>().Single();
        Assert.Equal(Theme.Light.Palette.FieldBorder.ToAvaloniaColor(), thumb.Background.ColorOf());

        t.Hover(thumb);
        Assert.Equal(Theme.Light.Palette.TextMuted.ToAvaloniaColor(), thumb.Background.ColorOf());

        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent });
        Assert.Equal(Theme.Light.Palette.Text.ToAvaloniaColor(), thumb.Background.ColorOf());

        thumb.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent });
        Assert.Equal(Theme.Light.Palette.TextMuted.ToAvaloniaColor(), thumb.Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_bar_that_hides_keeps_a_thin_thumb_at_its_outer_edge()
    {
        using var t = new MartletTestHost(new ViewProbe(() => ScrollView(ForEach(s_lines, line => Text(line)))));

        ScrollBar bar = VerticalBar(t);
        Thumb thumb = bar.GetVisualDescendants().OfType<Thumb>().Single();
        ScrollBarTheme theme = ScrollBarTheme.Default;
        Assert.False(bar.IsExpanded);
        Assert.Equal(theme.Thickness, bar.Bounds.Width);
        Assert.Equal(theme.CollapsedThickness, thumb.Bounds.Width);
        Assert.Equal(WindowWidth, t.BoundsOf(thumb).Right);
    }

    [AvaloniaFact]
    public void The_thumb_keeps_the_minimum_length_of_the_theme()
    {
        string[] many = [.. Enumerable.Range(1, 2000).Select(i => $"row {i}")];
        using var t = new MartletTestHost(
            new ViewProbe(() => ScrollView(ForEach(many, line => Text(line)))),
            themes: Theme.Light.Named("Long thumb").WithScrollBar(bars => bars with { MinThumbLength = 40 }));

        Assert.Equal(40, VerticalBar(t).GetVisualDescendants().OfType<Thumb>().Single().Bounds.Height);
    }

    [AvaloniaFact]
    public void A_text_field_scrolls_its_text_with_our_scroll_viewer()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(TextField("text", onChange: null))));

        Assert.Same(MartletThemes.ScrollViewer, t.Controls.OfType<ScrollViewer>().Single().Theme);
    }

    private static ScrollBar VerticalBar(MartletTestHost t) =>
        t.Controls.OfType<MartletScrollBar>().Single(bar => bar.Orientation == Avalonia.Layout.Orientation.Vertical);
}
