// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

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
/// <see langword="void"/> method), is reported without closing the application. The host also applies the zoom of the
/// interface (<see cref="WindowZoom"/>).
/// </para>
/// </remarks>
internal sealed class MartletHost : Border, IScopeHost
{
    private readonly View _root;
    private readonly Reconciler _reconciler;
    private readonly Action _themesChanged;
    private readonly EventHandler<PlatformColorValues> _systemColorsChanged;
    private readonly EventHandler<KeyEventArgs> _keyDown;
    private readonly DispatcherUnhandledExceptionEventHandler _dispatcherError;
    private readonly LayoutTransformControl _transform = new();
    private readonly WindowZoom _zoom;
    private readonly ThemeVariantScope _variant = new();
    private IPlatformSettings? _platform;
    private TopLevel? _window;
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
        _themesChanged = RequestUpdate;
        _systemColorsChanged = (_, colors) => Themes.SystemScheme = SchemeOf(colors);
        _keyDown = OnKeyDown;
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

    /// <inheritdoc/>
    public void RequestUpdate()
    {
        if (Interlocked.Exchange(ref _updatePending, 1) == 1)
        {
            return;
        }

        Dispatcher.UIThread.Post(Update);
    }

    /// <inheritdoc/>
    public void Report(Exception error)
    {
        if (UnhandledException is { } handler)
        {
            handler(error);
            return;
        }

        ErrorReporter.WriteToStandardError(error);
    }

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
        Themes.Changed += _themesChanged;
        HotReload.Register(this);
        _window = TopLevel.GetTopLevel(this);
        _window?.AddHandler(KeyDownEvent, _keyDown, RoutingStrategies.Bubble);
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
    /// in memory. Components keep their state.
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
        Dispatcher.UIThread.UnhandledException -= _dispatcherError;
        _window = null;
        _platform = null;
        _zoom.Release();
        _reconciler.Release();
    }

    private static ColorScheme SchemeOf(PlatformColorValues colors) =>
        colors.ThemeVariant == PlatformThemeVariant.Dark ? ColorScheme.Dark : ColorScheme.Light;

    // Runs the action of a control on behalf of this host, then updates the interface.
    private void Run(Action? action)
    {
        if (action is null)
        {
            return;
        }

        try
        {
            RunningAction.Run(this, action);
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
    // with the menus closed, then the zoom. A menu item takes over the zoom gesture that it declares. The system menu
    // bar, when shown, runs its own items: a key that the window receives as well does nothing more.
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || KeyMap.ToKeyCode(e.Key) is not { } key)
        {
            return;
        }

        Primitives.KeyModifiers modifiers = KeyMap.ToModifiers(e.KeyModifiers);
        if (MenuItemFor(key, modifiers) is not var (item, menuBar))
        {
            e.Handled = _zoom.Shortcut(key, modifiers, Run);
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
