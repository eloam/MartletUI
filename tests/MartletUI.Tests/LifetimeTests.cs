// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MartletUI.Tests.Probes;
using MartletUI.Theming;

namespace MartletUI.Tests;

/// <summary>
/// A closed window stays attached neither to the state nor to the components it displayed, and does not stay in memory
/// when its theme catalog or its components outlive it.
/// </summary>
public class LifetimeTests
{
    // A list many windows tall.
    private const int ListItems = 1000;

    [AvaloniaFact]
    public void Closing_the_window_detaches_the_components_and_keeps_their_state()
    {
        var probe = new CounterProbe();
        var t = new MartletTestHost(probe);
        t.ClickButton("+");
        Assert.NotNull(probe.Host);

        t.Dispose();
        // State changed after closing no longer wakes the window up.
        probe.Count++;

        Assert.Null(probe.Host);
        Assert.Equal(2, probe.Count);
    }

    [AvaloniaFact]
    public void A_closed_window_is_released_although_its_theme_catalog_and_component_live_on()
    {
        var themes = new Themes(Theme.Light, Theme.Dark);
        // Its state (signals) outlives the window.
        var component = new TaskListProbe();

        var hosts = Enumerable.Range(0, 5).Select(_ => OpenAndClose(component, themes)).ToList();
        SendPendingCompositionBatch();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(hosts, h => Assert.False(h.IsAlive, "A closed window should not be kept alive."));
        GC.KeepAlive(themes);
        GC.KeepAlive(component);
    }

    [AvaloniaFact]
    public void A_closed_window_with_a_list_is_released_although_its_items_live_on()
    {
        // The items outlive the windows: their signals, which the rows read, must not keep the rows.
        var component = new LazyListProbe(ListItems);

        var hosts = Enumerable.Range(0, 5).Select(_ => OpenScrollAndClose(component)).ToList();
        SendPendingCompositionBatch();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(hosts, h => Assert.False(h.IsAlive, "A closed window should not be kept alive by its list."));
        GC.KeepAlive(component);
    }

    [AvaloniaFact]
    public void A_closed_window_with_a_scroll_position_is_released_although_its_state_lives_on()
    {
        // The state of the position outlives the windows: its signal, which the list reads, must not keep the list.
        var component = new ScrollPositionProbe(ListItems);

        var hosts = Enumerable.Range(0, 5).Select(_ => OpenPositionAndClose(component)).ToList();
        SendPendingCompositionBatch();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(hosts, h => Assert.False(h.IsAlive, "A closed window should not be kept alive by its scroll position."));
        GC.KeepAlive(component);
    }

    [AvaloniaFact]
    public void A_closed_window_with_a_bound_zoom_is_released_although_its_state_lives_on()
    {
        // The state of the zoom outlives the windows: the scope that reads it must not keep them.
        var component = new ZoomProbe();

        var hosts = Enumerable.Range(0, 5).Select(_ => OpenZoomAndClose(component)).ToList();
        SendPendingCompositionBatch();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(hosts, h => Assert.False(h.IsAlive, "A closed window should not be kept alive by its zoom."));
        GC.KeepAlive(component);
    }

    [AvaloniaFact]
    public void A_closed_window_is_released_while_its_actions_run_on()
    {
        // The actions never end: one ignores its token, the other takes none.
        var component = new OngoingActionProbe();

        var hosts = Enumerable.Range(0, 5).Select(_ => OpenActAndClose(component)).ToList();
        SendPendingCompositionBatch();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(hosts, h => Assert.False(h.IsAlive, "A closed window should not be kept alive by an action that runs on."));
        Assert.Equal(10, component.Running);
    }

    [AvaloniaFact]
    public void A_closed_window_with_a_navigation_stack_is_released_although_its_path_and_screens_live_on()
    {
        // The path and the components of its screens outlive the windows: their signals must not keep the screens.
        var component = new ComponentDestinationProbe();

        var hosts = Enumerable.Range(0, 5).Select(_ => OpenNavigateAndClose(component)).ToList();
        SendPendingCompositionBatch();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.All(hosts, h => Assert.False(h.IsAlive, "A closed window should not be kept alive by its navigation stack."));
        GC.KeepAlive(component);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenNavigateAndClose(ComponentDestinationProbe component)
    {
        using var t = new MartletTestHost(component);
        // A covered screen, then the one on top, whose draft changes.
        component.Path.Add(component.Path.Count);
        t.Settle();
        component.Path.Add(component.Path.Count);
        t.Settle();
        component.Created[^1].Draft = "draft";
        t.Settle();
        return new WeakReference(t.Host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenPositionAndClose(ScrollPositionProbe component)
    {
        using var t = new MartletTestHost(component);
        // The list scrolls to a row, then the scrolling writes the position.
        component.Position = ListItems / 2;
        t.Settle();
        t.Settle();
        ScrollViewer scroller = t.Controls.OfType<ScrollViewer>().First();
        scroller.Offset = new Vector(0, scroller.Offset.Y + scroller.Viewport.Height);
        t.Settle();
        return new WeakReference(t.Host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenZoomAndClose(ZoomProbe component)
    {
        using var t = new MartletTestHost(component);
        component.Zoom += 0.1;
        t.Settle();
        return new WeakReference(t.Host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenScrollAndClose(LazyListProbe component)
    {
        using var t = new MartletTestHost(component);
        // Rows are built, recycled when they scroll away, then one of them follows its item.
        ScrollViewer scroller = t.Controls.OfType<ScrollViewer>().First();
        scroller.Offset = new Vector(0, scroller.Extent.Height / 2);
        t.Settle();
        t.Settle();
        ListItem item = component.Items[ListItems / 2];
        item.Done = !item.Done;
        t.Settle();
        return new WeakReference(t.Host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenActAndClose(OngoingActionProbe component)
    {
        using var t = new MartletTestHost(component);
        // Clicked without the pointer, for the reason given in OpenAndClose.
        t.ButtonLabeled("Avec jeton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        t.ButtonLabeled("Sans jeton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        t.Settle();
        return new WeakReference(t.Host);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenAndClose(TaskListProbe component, Themes themes)
    {
        using var t = new MartletTestHost(component, themes: themes);
        // State changes without the pointer: in the headless dispatcher, a click leaves an Avalonia gesture timer pending,
        // which keeps the pressed element (and its window) alive until it fires.
        component.Tasks[1].Done = !component.Tasks[1].Done;
        t.Settle();
        return new WeakReference(t.Host);
    }

    /// <summary>
    /// Without a screen, no render tick sends the last batch of the Avalonia compositor: it keeps the last closed window
    /// until the next rendering. A forced tick sends it, as the display of an application would.
    /// </summary>
    private static void SendPendingCompositionBatch()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
