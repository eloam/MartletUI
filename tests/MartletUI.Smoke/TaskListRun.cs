// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MartletUI.Smoke;

/// <summary>
/// Drives the task list of the sample app: it adds many tasks through the field, then scrolls the window through them,
/// checks that the list builds only the rows in view, and measures the time and the memory that scrolling takes.
/// </summary>
/// <param name="window">The window of the sample app.</param>
/// <param name="settleTime">The time that the layouts, the renderings and the timers take to settle after scrolling,
/// before the memory is measured: the rendering of the pages just scrolled still holds what they allocated.</param>
internal sealed class TaskListRun(Window window, TimeSpan settleTime)
{
    // The tasks added through the field: a list about sixty windows tall.
    private const int AddedTasks = 1000;

    // The rows that the list may have built at once: those in view (about fifteen in the window of the sample), and
    // those that Avalonia keeps around them. A list that built every row would have more than a thousand.
    private const int MaxBuiltRows = 50;

    // The passes through the whole list, down then up, after which the managed heap is measured: what the first pass
    // allocates once (compiled code, caches of text) is not counted as a leak.
    private const int WarmUpPasses = 1;

    // The passes over which the leak is measured. Since the task list binds its scroll position, which scrolling writes
    // on each page, some runs end with about 1 MiB more on the managed heap, held once and not per page: over 5 passes
    // (410 pages), it gave 2,400 bytes per page in two runs out of three; over 15, 395 and -1,376 bytes per page.
    private const int MeasuredPasses = 15;

    // The managed heap may grow by this much per page scrolled at most. Its noise is -1,400 to 800 bytes per page over 15
    // passes; a leak of 1,000 bytes per row built, injected to check this limit, gives 23,000 bytes per page, while 64
    // bytes per row (680 bytes per page) stays in the noise. A row whose controls or nodes are never released is a few
    // kibibytes.
    private const double MaxGrowthPerPageBytes = 1024;

    // The directions of scrolling, as a factor of the height of a page.
    private const int Down = 1;
    private const int Up = -1;

    private const string FieldPlaceholder = "What needs to be done?";
    private const string AddLabel = "Add";
    private const string TaskPrefix = "Task ";

    private readonly List<double> _pageMilliseconds = [];
    private int _mostBuiltRows;

    /// <summary>
    /// Gets the time that adding one task took, in milliseconds.
    /// </summary>
    public double MillisecondsPerTask { get; private set; }

    /// <summary>
    /// Gets the rows built after the tasks were added.
    /// </summary>
    public int BuiltRowsAfterAdding { get; private set; }

    /// <summary>
    /// Gets the growth of the managed heap per page scrolled over the measured passes, in bytes.
    /// </summary>
    public double GrowthPerPage { get; private set; }

    /// <summary>
    /// Adds the tasks, scrolls through them, and checks what the list shows along the way.
    /// </summary>
    /// <exception cref="InvalidOperationException">The list does not show the tasks, or builds more rows than are in
    /// view.</exception>
    public void Drive()
    {
        (TextBox field, Button add, ItemsControl list, ScrollViewer scroller) = UiThread.Invoke(FindControls);
        int initialTasks = UiThread.Invoke(() => list.ItemCount);
        AddTasks(field, add);
        int tasks = UiThread.Invoke(() => list.ItemCount, DispatcherPriority.Background);
        if (tasks != initialTasks + AddedTasks)
            throw new InvalidOperationException($"The task list has {tasks} rows after {AddedTasks} tasks were added to {initialTasks}.");

        BuiltRowsAfterAdding = UiThread.Invoke(() => BuiltRows(list));
        CheckBuiltRows(BuiltRowsAfterAdding);
        for (int pass = 0; pass < WarmUpPasses; pass++)
            ScrollThrough(list, scroller);

        _pageMilliseconds.Clear();
        Thread.Sleep(settleTime);
        var warmedUp = MemorySample.Take();
        for (int pass = 0; pass < MeasuredPasses; pass++)
            ScrollThrough(list, scroller);

        Thread.Sleep(settleTime);
        var scrolled = MemorySample.Take();
        GrowthPerPage = (double)(scrolled.ManagedBytes - warmedUp.ManagedBytes) / _pageMilliseconds.Count;
    }

    /// <summary>
    /// Checks that scrolling does not leak memory.
    /// </summary>
    /// <exception cref="InvalidOperationException">The managed heap grows with the pages scrolled.</exception>
    public void CheckGrowth()
    {
        if (GrowthPerPage > MaxGrowthPerPageBytes)
        {
            throw new InvalidOperationException(string.Create(
                CultureInfo.InvariantCulture,
                $"The managed heap grows by {GrowthPerPage:F1} bytes per page scrolled, more than {MaxGrowthPerPageBytes}: the rows that scroll away are not released."));
        }
    }

    /// <summary>
    /// Writes the measurements to a report, in Markdown.
    /// </summary>
    /// <param name="report">The report to write to.</param>
    public void AppendReport(StringBuilder report)
    {
        double[] pages = [.. _pageMilliseconds];
        report
            .AppendLine(CultureInfo.InvariantCulture, $"Task list: {AddedTasks} tasks added through the field, {MillisecondsPerTask:F2} ms per task; {BuiltRowsAfterAdding} rows built (at most {MaxBuiltRows}).")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Scrolling through the tasks {MeasuredPasses} times, down then up: {pages.Length} pages, {pages.Average():F2} ms per page (worst {pages.Max():F1} ms), at most {_mostBuiltRows} rows built; the managed heap grows by {GrowthPerPage:F1} bytes per page (at most {MaxGrowthPerPageBytes}).");
    }

    // The field and the button that add a task, the task list, and the scroll view of the window that holds it.
    private (TextBox Field, Button Add, ItemsControl List, ScrollViewer Scroller) FindControls()
    {
        Visual[] visuals = [.. window.GetVisualDescendants()];
        return (
            visuals.OfType<TextBox>().Single(field => field.PlaceholderText == FieldPlaceholder),
            visuals.OfType<Button>().Single(button => Equals(button.Content, AddLabel)),
            visuals.OfType<ItemsControl>().Single(list => list.ItemsPanelRoot is VirtualizingStackPanel),
            visuals.OfType<ScrollViewer>().Single(scroller => !scroller.GetVisualAncestors().OfType<ScrollViewer>().Any()));
    }

    // Types each title as a user does (the text of the field), then clicks "Add".
    private void AddTasks(TextBox field, Button add)
    {
        var clock = Stopwatch.StartNew();
        for (int task = 1; task <= AddedTasks; task++)
        {
            string title = string.Create(CultureInfo.InvariantCulture, $"{TaskPrefix}{task}");
            UiThread.Invoke(() =>
            {
                field.Text = title;
                add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
        }

        // At a lower priority than the updates, so that any update still queued runs first.
        UiThread.Invoke(() => 0, DispatcherPriority.Background);
        MillisecondsPerTask = clock.Elapsed.TotalMilliseconds / AddedTasks;
    }

    // The offset one page further in a direction, or null at the end. The extent is estimated from the rows measured so
    // far: the end is read again after each page.
    private static double? NextOffset(ScrollViewer scroller, int direction) => UiThread.Invoke<double?>(() =>
    {
        double end = Math.Max(0, scroller.Extent.Height - scroller.Viewport.Height);
        double offset = Math.Clamp(scroller.Offset.Y + (direction * scroller.Viewport.Height), 0, end);
        return offset == scroller.Offset.Y ? null : offset;
    });

    // Scrolls the window down to the end, one page at a time, checks that the last task is shown, then scrolls back up.
    private void ScrollThrough(ItemsControl list, ScrollViewer scroller)
    {
        for (double? offset = NextOffset(scroller, Down); offset is { } y; offset = NextOffset(scroller, Down))
            ScrollTo(list, scroller, y);

        string last = string.Create(CultureInfo.InvariantCulture, $"{TaskPrefix}{AddedTasks}");
        if (!UiThread.Invoke(() => window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == last && text.IsEffectivelyVisible)))
            throw new InvalidOperationException($"The task '{last}' is not shown at the end of the list.");

        for (double? offset = NextOffset(scroller, Up); offset is { } y; offset = NextOffset(scroller, Up))
            ScrollTo(list, scroller, y);
    }

    // Scrolls to an offset, lays out the window, and waits for the update that releases the rows that scrolled away.
    private void ScrollTo(ItemsControl list, ScrollViewer scroller, double offset)
    {
        var clock = Stopwatch.StartNew();
        UiThread.Invoke(() =>
        {
            scroller.Offset = new Vector(scroller.Offset.X, offset);
            window.UpdateLayout();
        });
        int built = UiThread.Invoke(() => BuiltRows(list), DispatcherPriority.Background);
        _pageMilliseconds.Add(clock.Elapsed.TotalMilliseconds);
        _mostBuiltRows = Math.Max(_mostBuiltRows, built);
        CheckBuiltRows(built);
    }

    private static int BuiltRows(ItemsControl list) => list.GetRealizedContainers().Count();

    private static void CheckBuiltRows(int built)
    {
        if (built > MaxBuiltRows)
            throw new InvalidOperationException($"The task list built {built} rows, more than the {MaxBuiltRows} that can be in view.");
    }
}
