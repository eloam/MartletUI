// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MartletUI.Hosting;
using MartletUI.State;
using MartletUI.Theming;
using MartletUI.Widgets;

namespace MartletUI.Tests;

/// <summary>
/// A real Avalonia window without a screen: the component is displayed by the real engine and drawn by Skia. Clicks,
/// hover and typing go through the input of the platform, as for a user.
/// </summary>
internal sealed class MartletTestHost : IDisposable
{
    private readonly List<Exception> _errors = [];

    public MartletTestHost(Component root, double width = 400, double height = 300, Themes? themes = null, bool showErrors = false)
    {
        Host = new MartletHost(root, themes ?? Themes.Default) { ShowErrors = showErrors };
        Host.UnhandledException += _errors.Add;
        Window = new Window { Width = width, Height = height, Content = Host };
        Window.Show();
        Settle();
    }

    public Window Window { get; }

    public MartletHost Host { get; }

    /// <summary>
    /// Gets the scopes re-evaluated, the scopes kept and the total at the last update.
    /// </summary>
    public UpdateStats Stats => Host.LastUpdate;

    /// <summary>
    /// Gets the errors reported by actions, without the application stopping.
    /// </summary>
    public IReadOnlyList<Exception> Errors => _errors;

    public IEnumerable<Control> Controls => Window.GetVisualDescendants().OfType<Control>();

    public Button ButtonLabeled(string label) =>
        Controls.OfType<Button>().Single(b => AutomationProperties.GetName(b) == label);

    public bool HasButton(string label) => Controls.OfType<Button>().Any(b => AutomationProperties.GetName(b) == label);

    /// <summary>
    /// Gets the only text field of the window.
    /// </summary>
    public TextBox Field => Controls.OfType<TextBox>().Single();

    /// <summary>
    /// Returns a checkbox by its label (<see langword="null"/>: the checkbox without a label).
    /// </summary>
    public CheckBox CheckBoxLabeled(string? label) => Controls.OfType<CheckBox>().Single(b => Equals(b.Content, label));

    /// <summary>
    /// Gets the texts displayed by <c>Text</c> views (not the labels of buttons, checkboxes and fields), including those
    /// that scroll and those of the rows of lists.
    /// </summary>
    public IReadOnlyList<TextBlock> Texts =>
        [.. Controls.OfType<TextBlock>().Where(t =>
            !t.GetVisualAncestors().TakeWhile(a => a != Host).Any(a => a is TemplatedControl and not (ScrollViewer or MartletList)))];

    public TextBlock TextShowing(string text) => Texts.Single(t => t.Text == text);

    public bool HasText(string text) => Texts.Any(t => t.Text == text);

    /// <summary>
    /// Returns the bounds of a control in the window.
    /// </summary>
    public Rect BoundsOf(Control control) =>
        new(control.TranslatePoint(default, Window) ?? throw new InvalidOperationException("The control is not in the window."),
            control.Bounds.Size);

    public void ClickButton(string label) => Click(ButtonLabeled(label));

    public void Click(Control control) => ClickAt(BoundsOf(control).Center);

    public void ClickAt(Point point)
    {
        Window.MouseDown(point, MouseButton.Left);
        Window.MouseUp(point, MouseButton.Left);
        Settle();
    }

    /// <summary>
    /// Moves the pointer over a control, without clicking.
    /// </summary>
    public void Hover(Control control)
    {
        Window.MouseMove(BoundsOf(control).Center);
        Settle();
    }

    /// <summary>
    /// Types text into the focused control.
    /// </summary>
    public void Type(string text)
    {
        Window.KeyTextInput(text);
        Settle();
    }

    /// <summary>
    /// Gets the command key of the platform (Cmd on macOS, Ctrl elsewhere): the one the user holds for a shortcut
    /// declared as <c>"Ctrl+…"</c>.
    /// </summary>
    public static RawInputModifiers Command =>
        Primitives.KeyGesture.CommandModifier == Primitives.KeyModifiers.Meta ? RawInputModifiers.Meta : RawInputModifiers.Control;

    public void Press(Key key, PhysicalKey physicalKey, RawInputModifiers modifiers = RawInputModifiers.None, string? keySymbol = null)
    {
        Window.KeyPress(key, modifiers, physicalKey, keySymbol);
        Window.KeyRelease(key, modifiers, physicalKey, keySymbol);
        Settle();
    }

    /// <summary>
    /// Presses Alt, does the presses of <paramref name="whileHeld"/> with Alt held, then releases Alt: Avalonia opens
    /// the menu bar when Alt is pressed and released alone.
    /// </summary>
    public void HoldingAlt(Action whileHeld)
    {
        Window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
        whileHeld();
        Window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);
        Settle();
    }

    /// <summary>
    /// Returns the color of a pixel of the window, after a complete rendering by Skia.
    /// </summary>
    public Color PixelAt(double x, double y)
    {
        using WriteableBitmap frame = Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("The window has not been rendered.");
        using ILockedFramebuffer buffer = frame.Lock();
        int value = Marshal.ReadInt32(buffer.Address, (int)y * buffer.RowBytes + (int)x * 4);
        byte c0 = (byte)value, c1 = (byte)(value >> 8), c2 = (byte)(value >> 16), a = (byte)(value >> 24);
        return buffer.Format == PixelFormat.Rgba8888 ? Color.FromArgb(a, c0, c1, c2) : Color.FromArgb(a, c2, c1, c0);
    }

    /// <summary>
    /// Runs the user interface thread (await continuations, timers) until a condition is true.
    /// </summary>
    public void WaitUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        long deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 > deadline)
                throw new TimeoutException("The condition was not met in time.");
            Thread.Sleep(10);
            Settle();
        }
    }

    public void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        Window.UpdateLayout();
    }

    public void Dispose()
    {
        Window.Close();
        Dispatcher.UIThread.RunJobs();
    }
}
