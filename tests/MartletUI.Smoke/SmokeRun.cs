// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MartletUI.Smoke;

/// <summary>
/// Drives the window of the sample app from a background thread: it waits for the window, saves an image of it, clicks
/// the "+" button of the counter many times, scrolls through a long task list, and measures the memory of the process
/// along the way.
/// </summary>
/// <param name="output">The folder where the image and the report are written.</param>
internal sealed class SmokeRun(string output)
{
    // The clicks on "+" before the leak is measured: what the first updates allocate once (compiled code, caches) is
    // not counted as a leak.
    private const int WarmUpUpdates = 100;

    // The clicks on "+" in each series over which the leak is measured.
    private const int Updates = 10000;

    // The series of clicks. A leak makes the managed heap grow in each of them. Memory that is allocated once, or held
    // for a while then freed, changes it in some of them only: the median leaves it out.
    private const int Series = 3;

    // The managed heap may grow by this much per update at most. A subscription that is never removed (a delegate and
    // its place in a list) is about 100 bytes, a control or a node that is never released a few kibibytes.
    private const double MaxGrowthPerUpdateBytes = 32;

    private const string IncrementLabel = "+";
    private const double StandardDpi = 96;
    private const double BytesPerMebibyte = 1024 * 1024;

    // The first start compiles the code just in time, and a runner of continuous integration can be slow.
    private static readonly TimeSpan s_startTimeout = TimeSpan.FromSeconds(60);

    // After the window appears, and after the updates: time for the layouts, the renderings and the timers to settle.
    private static readonly TimeSpan s_settleTime = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan s_pollInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Gets a value indicating whether every check passed.
    /// </summary>
    public bool Succeeded { get; private set; }

    private static string PlatformName =>
        OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";

    /// <summary>
    /// Runs the checks, then closes the sample app.
    /// </summary>
    public void Drive()
    {
        try
        {
            Window window = WaitForWindow();
            Thread.Sleep(s_settleTime);
            UiThread.Invoke(CheckThread);
            string image = UiThread.Invoke(() => SaveImage(window));
            var started = MemorySample.Take();
            (Button increment, TextBlock[] zeros) = UiThread.Invoke(() => FindCounter(window));
            ClickIncrement(increment, zeros, WarmUpUpdates, WarmUpUpdates);
            List<MemorySample> samples = [MemorySample.Take()];
            for (int series = 1; series <= Series; series++)
            {
                ClickIncrement(increment, zeros, Updates, UpdatesAfter(series));
                samples.Add(MemorySample.Take());
            }

            double[] growths = [.. samples.Zip(samples.Skip(1), GrowthPerUpdate)];
            double growthPerUpdate = growths.Order().ElementAt(Series / 2);
            var tasks = new TaskListRun(window, s_settleTime);
            tasks.Drive();
            Report(image, started, samples, growths, tasks);
            if (growthPerUpdate > MaxGrowthPerUpdateBytes)
            {
                throw new InvalidOperationException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"The managed heap grows by {growthPerUpdate:F1} bytes per update, more than {MaxGrowthPerUpdateBytes}: an update leaks memory."));
            }

            tasks.CheckGrowth();
            Succeeded = true;
        }
        catch (Exception exception) when (exception is TimeoutException or InvalidOperationException)
        {
            Console.Error.WriteLine($"The sample app failed its checks: {exception.Message}");
        }
        finally
        {
            Quit();
        }
    }

    private static int UpdatesAfter(int series) => WarmUpUpdates + (series * Updates);

    private static double GrowthPerUpdate(MemorySample before, MemorySample after) =>
        (double)(after.ManagedBytes - before.ManagedBytes) / Updates;

    // The lifetime and its window are created on the interface thread: the dispatcher is used only once they exist.
    private static Window WaitForWindow()
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < s_startTimeout)
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: Window window }
                && UiThread.Invoke(() => window.IsVisible && window.Bounds.Width > 0))
            {
                return window;
            }

            Thread.Sleep(s_pollInterval);
        }

        throw new TimeoutException($"The window of the sample app did not appear within {s_startTimeout.TotalSeconds} seconds.");
    }

    // On Windows, the interface runs on a single-threaded apartment (OLE: clipboard, drag and drop), which MartletApp.Run
    // creates when its caller is not one.
    private static void CheckThread()
    {
        if (OperatingSystem.IsWindows() && Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            throw new InvalidOperationException("The user interface does not run on a single-threaded apartment (STA) thread.");
    }

    // The image is saved before it is checked, so that a failure can be looked at.
    private string SaveImage(Window window)
    {
        double scaling = window.RenderScaling;
        using var bitmap = new RenderTargetBitmap(
            PixelSize.FromSize(window.ClientSize, scaling),
            new Vector(StandardDpi * scaling, StandardDpi * scaling));
        bitmap.Render(window);
        string path = Path.Combine(output, $"sample-app-{PlatformName}.png");
        bitmap.Save(path, PngBitmapEncoderOptions.Default);
        if (CountColors(bitmap) == 1)
            throw new InvalidOperationException($"The window is drawn in a single color: its content was not rendered ({path}).");

        return path;
    }

    private static int CountColors(Bitmap bitmap)
    {
        PixelSize size = bitmap.PixelSize;
        uint[] pixels = new uint[size.Width * size.Height];
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            bitmap.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), pixels.Length * sizeof(uint), size.Width * sizeof(uint));
        }
        finally
        {
            handle.Free();
        }

        return pixels.Distinct().Count();
    }

    // The "+" button of the counter, and the texts that show 0 at the start: the label of the counter is one of them.
    private static (Button Increment, TextBlock[] Zeros) FindCounter(Window window) => (
        window.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, IncrementLabel)),
        window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Text == "0").ToArray());

    // Clicks "+" as a user does (the Click event of the button), then checks that the label of the counter, which showed
    // 0, shows the number of clicks so far: the updates reached the same control.
    private static void ClickIncrement(Button increment, TextBlock[] zeros, int clicks, int expectedCount)
    {
        for (int click = 0; click < clicks; click++)
            UiThread.Invoke(() => increment.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));

        // At a lower priority than the updates, so that any update still queued runs first.
        string expected = expectedCount.ToString(CultureInfo.InvariantCulture);
        if (UiThread.Invoke(() => zeros.Count(text => text.Text == expected), DispatcherPriority.Background) != 1)
            throw new InvalidOperationException($"The counter does not show '{expected}' after {expectedCount} clicks on '{IncrementLabel}'.");

        Thread.Sleep(s_settleTime);
    }

    private void Report(
        string image, MemorySample started, List<MemorySample> samples, double[] growths, TaskListRun tasks)
    {
        IEnumerable<string> growthTexts = growths.Select(growth => growth.ToString("F1", CultureInfo.InvariantCulture));
        StringBuilder builder = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"### Sample app on {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture}), {RuntimeInformation.FrameworkDescription}")
            .AppendLine()
            .AppendLine("| Moment | Managed heap | Working set |")
            .AppendLine("|---|---|---|")
            .AppendLine(Row("After the start", started))
            .AppendJoin(Environment.NewLine, samples.Select((sample, series) => Row($"After {UpdatesAfter(series)} updates", sample)))
            .AppendLine()
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Growth of the managed heap over {Series} series of {Updates} updates: {string.Join(", ", growthTexts)} bytes per update (median at most {MaxGrowthPerUpdateBytes}).")
            .AppendLine();
        tasks.AppendReport(builder);
        string report = builder
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"Image of the window: `{Path.GetFileName(image)}`.")
            .ToString();
        Console.WriteLine(report);
        File.WriteAllText(Path.Combine(output, $"sample-app-{PlatformName}.md"), report);

        // The summary of the job, on GitHub Actions.
        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
            File.AppendAllText(summary, report);
    }

    private static string Row(string moment, MemorySample sample) => string.Create(
        CultureInfo.InvariantCulture,
        $"| {moment} | {sample.ManagedBytes / BytesPerMebibyte:F2} MiB | {sample.WorkingSetBytes / BytesPerMebibyte:F1} MiB |");

    private static void Quit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime)
        {
            UiThread.Invoke(MartletApp.Quit);
            return;
        }

        // The user interface never started: the entry point of the sample would never return.
        Console.Error.WriteLine("The sample app did not start.");
        Environment.Exit(Program.Failure);
    }
}
