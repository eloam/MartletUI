// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MartletUI.Menus;
using MartletUI.Primitives;
using MartletUI.Reconciliation;
using MartletUI.Runtime;
using MartletUI.State;
using MartletUI.Theming;
using MartletUI.Views;

namespace MartletUI.Hosting;

/// <summary>
/// Represents the Avalonia control that displays a component: it owns the reconciler and applies the updates requested
/// by state changes.
/// </summary>
/// <remarks>
/// <para>
/// The action of a control (a click, a keystroke) is followed immediately by its update, so that the next event sees the
/// new state; a change that comes from elsewhere (the continuation of an <see langword="await"/>, another thread)
/// schedules the update on the user interface thread.
/// </para>
/// <para>
/// An error in an action, or later on the user interface thread (the continuation of an <see langword="async"/>
/// <see langword="void"/> method), is reported without closing the application. An asynchronous action receives a token
/// that the host cancels when the window closes. The host also applies the zoom of the interface
/// (<see cref="WindowZoom"/>), and goes back in the navigation stacks for the back keys and the back button of the mouse
/// (<see cref="BackNavigation"/>).
/// </para>
/// <para>
/// An action acts on the navigation stack above its control (<c>Navigation.Back()</c>). An action declared outside any
/// stack (a menu item, a shortcut) acts on the innermost visible stack, found when the action asks for it, through a weak
/// reference to the host: an action that awaits does not keep a closed window.
/// </para>
/// </remarks>
[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "A control is not disposable: the token source is disposed when the host leaves the visual tree, where it releases everything else.")]
internal sealed class MartletHost : Border, IScopeHost
{
    // The token of an action run while the host is detached: the window is closed already.
    private static readonly CancellationToken s_closed = new(canceled: true);

    private readonly View _root;
    private readonly Reconciler _reconciler;
    private readonly Action _themesChanged;
    private readonly EventHandler<PlatformColorValues> _systemColorsChanged;
    private readonly EventHandler<KeyEventArgs> _keyDown;
    private readonly EventHandler<KeyEventArgs> _backKeyDown;
    private readonly EventHandler<PointerPressedEventArgs> _pointerPressed;
    private readonly DispatcherUnhandledExceptionEventHandler _dispatcherError;
    private readonly LayoutTransformControl _transform = new();
    private readonly Func<NavigationHandle?> _findNavigation;
    private readonly WindowZoom _zoom;
    private readonly ThemeVariantScope _variant = new();
    private IPlatformSettings? _platform;
    private TopLevel? _window;
    private CancellationTokenSource? _closing;
    private int _updatePending = 1;
    private bool _attached;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartletHost"/> class.
    /// </summary>
    /// <param name="root">The root component.</param>
    /// <param name="themes">The theme catalog of the application.</param>
    public MartletHost(Component root, Themes themes)
    {
        _root = root;
        Themes = themes;
        _reconciler = new Reconciler(this, Run);
        var host = new WeakReference<MartletHost>(this);
        _findNavigation = () => host.TryGetTarget(out MartletHost? alive) ? alive.NearestNavigation() : null;
        _themesChanged = RequestUpdate;
        _systemColorsChanged = (_, colors) => Themes.SystemScheme = SchemeOf(colors);
        _keyDown = OnKeyDown;
        _backKeyDown = OnBackKeyDown;
        _pointerPressed = OnPointerPressed;
        _dispatcherError = OnDispatcherError;
        _zoom = new WindowZoom(_transform, RequestUpdate);
        _transform.Child = _variant;
        Child = _transform;
    }

    /// <summary>
    /// Occurs when an action throws, synchronously or asynchronously. Without a subscriber, the error is written to the
    /// standard error output and to the debugger.
    /// </summary>
    public event Action<Exception>? UnhandledException;

    /// <summary>
    /// Gets the theme catalog of the application.
    /// </summary>
    public Themes Themes { get; }

    /// <summary>
    /// Gets the zoom of the interface, from <see cref="WindowZoom.Min"/> to <see cref="WindowZoom.Max"/> (1 is 100 %), on
    /// top of the scale factor of the display: the layout is computed again at the new size and text stays sharp.
    /// </summary>
    public double Zoom => _zoom.Value;

    /// <summary>
    /// Gets or sets a value indicating whether Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) zoom in, zoom out and reset the
    /// zoom.
    /// </summary>
    public bool ZoomShortcuts
    {
        get => _zoom.ShortcutsEnabled;
        set => _zoom.ShortcutsEnabled = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a view whose code throws shows its error in its place.
    /// </summary>
    public bool ShowErrors
    {
        get => _reconciler.ShowErrors;
        set => _reconciler.ShowErrors = value;
    }

    /// <summary>
    /// Gets the outcome of the last update: scopes re-evaluated, scopes kept, total.
    /// </summary>
    public UpdateStats LastUpdate => _reconciler.LastStats;

    /// <summary>
    /// Gets the control of the root view, below the theme variant scope of Avalonia.
    /// </summary>
    internal Control? Content => _variant.Child;

    // Where the errors go: the error handler of the application, else the standard error output. Neither references the
    // host, so an action that keeps it does not keep the window in memory.
    private Action<Exception> ErrorHandler => UnhandledException ?? ErrorReporter.WriteToStandardError;

    /// <inheritdoc/>
    public void RequestUpdate()
    {
        if (Interlocked.Exchange(ref _updatePending, 1) == 1)
        {
            return;
        }

        // Without the context of the action that changed the state (after an await): the views are computed outside any
        // action.
        using (ExecutionContext.SuppressFlow())
        {
            Dispatcher.UIThread.Post(Update);
        }
    }

    /// <inheritdoc/>
    public void Report(Exception error) => ErrorHandler(error);

    /// <inheritdoc/>
    public void Reload() => Dispatcher.UIThread.Post(() =>
    {
        _reconciler.MarkAllDirty();
        Interlocked.Exchange(ref _updatePending, 1);
        Update();
    });

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        _closing = new CancellationTokenSource();
        Themes.Changed += _themesChanged;
        HotReload.Register(this);
        _window = TopLevel.GetTopLevel(this);
        _window?.AddHandler(KeyDownEvent, _keyDown, RoutingStrategies.Bubble);
        _window?.AddHandler(KeyDownEvent, _backKeyDown, RoutingStrategies.Tunnel);
        _window?.AddHandler(PointerPressedEvent, _pointerPressed, RoutingStrategies.Tunnel);
        Dispatcher.UIThread.UnhandledException += _dispatcherError;

        // The light or dark mode of the system is followed as long as the window is open.
        _platform = this.GetPlatformSettings();
        if (_platform is not null)
        {
            Themes.SystemScheme = SchemeOf(_platform.GetColorValues());
            _platform.ColorValuesChanged += _systemColorsChanged;
        }

        Interlocked.Exchange(ref _updatePending, 1);
        Update();
    }

    /// <summary>
    /// Releases what the host subscribed to when the window closes (or the host is removed).
    /// </summary>
    /// <remarks>
    /// The scopes unsubscribe from their state, and the host from the theme catalog, hot reload, the platform settings,
    /// the dispatcher and the keyboard of the window; otherwise, state or a catalog that outlives the window would keep it
    /// in memory. Components keep their state. Then the token of the asynchronous actions is cancelled, once the views
    /// have disappeared.
    /// </remarks>
    /// <param name="e">The event data.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
        Themes.Changed -= _themesChanged;
        HotReload.Unregister(this);
        if (_platform is not null)
        {
            _platform.ColorValuesChanged -= _systemColorsChanged;
        }

        _window?.RemoveHandler(KeyDownEvent, _keyDown);
        _window?.RemoveHandler(KeyDownEvent, _backKeyDown);
        _window?.RemoveHandler(PointerPressedEvent, _pointerPressed);
        Dispatcher.UIThread.UnhandledException -= _dispatcherError;
        _window = null;
        _platform = null;
        _zoom.Release();
        _reconciler.Release();
        CancelActions();
    }

    private static ColorScheme SchemeOf(PlatformColorValues colors) =>
        colors.ThemeVariant == PlatformThemeVariant.Dark ? ColorScheme.Dark : ColorScheme.Light;

    // The window closed: the asynchronous actions that run on are told to stop. A continuation that the cancellation
    // runs at once changes state that no scope reads any more.
    private void CancelActions()
    {
        if (_closing is null)
        {
            return;
        }

        _closing.Cancel();
        _closing.Dispose();
        _closing = null;
    }

    // Runs an action declared outside any stack (a menu item, a shortcut of the window).
    private void Run(Action? action) => Run(action, navigation: null);

    // Runs the action of a control on behalf of this host, then updates the interface. The action receives where its
    // errors go, its token and the stack above its control, not the host; without a stack, the host finds one when the
    // action asks for it.
    private void Run(Action? action, NavigationHandle? navigation)
    {
        if (action is null)
        {
            return;
        }

        try
        {
            var context = new ActionContext(
                ErrorHandler, _closing?.Token ?? s_closed, navigation, navigation is null ? _findNavigation : null);
            RunningAction.Run(context, action);
        }
        catch (Exception exception)
        {
            Report(exception);
        }

        Update();
    }

    private void Update()
    {
        if (!_attached || Interlocked.Exchange(ref _updatePending, 0) == 0)
        {
            return;
        }

        Control content = _reconciler.Update(_root, Themes);
        if (!ReferenceEquals(_variant.Child, content))
        {
            ControlTree.Detach(content);
            _variant.Child = content;
        }

        bool zoomWrittenBack = _zoom.Apply(_reconciler.RootZoom);
        if (_reconciler.RootTheme is { } theme)
        {
            this.SetBrush(BackgroundProperty, theme.Palette.Page);

            // What Fluent still draws (scroll bars, the window) follows the mode of the root view.
            _variant.RequestedThemeVariant = theme.Scheme == ColorScheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        // A bound zoom outside the bounds was written back to its state: the views that show it follow in this frame.
        if (zoomWrittenBack)
        {
            Update();
        }
    }

    // Window shortcuts, received after the focused control (a field keeps its editing keys): those of the menu bar, even
    // with the menus closed, then going back (the back keys that a text field leaves), then the zoom. A menu item takes
    // over the zoom or back gesture that it declares. The system menu bar, when shown, runs its own items: a key that the
    // window receives as well does nothing more.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var code = KeyMap.ToKeyCode(e.Key);
        Primitives.KeyModifiers modifiers = KeyMap.ToModifiers(e.KeyModifiers);
        if (code is not { } key || MenuItemFor(key, modifiers) is not var (item, menuBar))
        {
            e.Handled = (BackNavigation.IsBackKey(e, _platform?.HotkeyConfiguration) && GoBack())
                || (code is { } zoomKey && _zoom.Shortcut(zoomKey, modifiers, Run));
            return;
        }

        if (menuBar.UsesSystemBar)
        {
            return;
        }

        if (item.IsEnabled)
        {
            Run(item.Action);
        }

        e.Handled = true;
    }

    // The back keys go back on their way to the focused control: otherwise the window would take the arrows first to
    // move the focus (the XY focus navigation of Avalonia), Alt+← included. A text field receives them first, since it
    // uses the arrows (Option+← moves the caret by a word on macOS): they go back after it only if it leaves them
    // (OnKeyDown). A menu item that declares a back key keeps it.
    private void OnBackKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled
            || _window?.FocusManager?.GetFocusedElement() is TextBox
            || !BackNavigation.IsBackKey(e, _platform?.HotkeyConfiguration)
            || (KeyMap.ToKeyCode(e.Key) is { } key && MenuItemFor(key, KeyMap.ToModifiers(e.KeyModifiers)) is not null))
        {
            return;
        }

        e.Handled = GoBack();
    }

    // The back button of the mouse goes back before a control under the pointer takes the press.
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (BackNavigation.IsBackButton(e) && GoBack())
        {
            e.Handled = true;
        }
    }

    // The stack of an action declared outside any stack: the innermost visible one, while the window is open.
    private NavigationHandle? NearestNavigation() =>
        _window is null ? null : BackNavigation.Nearest(this, _window.FocusManager?.GetFocusedElement())?.Handle;

    // Goes back in the innermost visible stack that can, as the action of a control.
    private bool GoBack()
    {
        if (BackNavigation.Target(this, _window?.FocusManager?.GetFocusedElement()) is not { Back: { } back })
        {
            return false;
        }

        Run(back);
        return true;
    }

    // The item of the menu bar whose shortcut is the key, with the bar that shows it.
    private (MenuItemView Item, MartletMenuBar MenuBar)? MenuItemFor(KeyCode key, Primitives.KeyModifiers modifiers)
    {
        if (_reconciler.MenuBar is not { View: MenuBarView bar, Content: MartletMenuBar menuBar })
        {
            return null;
        }

        bool editing = _window?.FocusManager?.GetFocusedElement() is TextBox;
        return MenuShortcuts.Find(bar, key, modifiers, editing) is { } item ? (item, menuBar) : null;
    }

    // An exception thrown later on the user interface thread, outside Run: the continuation of an async void action,
    // for example. It is reported like an action error, without closing the application; with several windows, the
    // first host that sees it reports it.
    private void OnDispatcherError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        e.Handled = true;
        Report(e.Exception);
    }
}
