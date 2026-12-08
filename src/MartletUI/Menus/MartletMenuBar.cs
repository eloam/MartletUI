// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MartletUI.Views;

namespace MartletUI.Menus;

/// <summary>
/// Represents the menu bar of a window: drawn at the top of the window, or exported to the menu bar of the system when
/// the platform has one (macOS).
/// </summary>
/// <remarks>
/// <para>
/// The drawn bar and the system menus are both kept up to date; the platform decides which one shows. With the system
/// bar, the items that have a role (About, Settings, Quit) go to the application menu (<see cref="ApplicationMenu"/>).
/// </para>
/// <para>
/// Alt pressed and released alone opens the drawn bar, as in Avalonia; Alt released after another key does not, even
/// when a handler of the window took that key before Avalonia saw it (the back key of a navigation stack).
/// </para>
/// </remarks>
internal sealed class MartletMenuBar : Menu
{
    private IReadOnlyList<View> _menus = [];
    private Action<Action?>? _run;
    private ApplicationMenu? _application;
    private TopLevel? _window;

    // Whether a key other than Alt went down with Alt held, until Alt is released.
    private bool _altCombined;

    /// <summary>
    /// Gets the menus exported to the menu bar of the system.
    /// </summary>
    public NativeMenu SystemMenu { get; } = [];

    /// <summary>
    /// Gets a value indicating whether the system shows the menus, in its own menu bar; the drawn bar is then hidden.
    /// </summary>
    public bool UsesSystemBar { get; private set; }

    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(Menu);

    /// <summary>
    /// Opens the bar, unless Alt is held after another key went down with it.
    /// </summary>
    /// <remarks>
    /// Avalonia opens the bar when Alt is released alone, but it only sees the keys that no handler took: after Alt+←,
    /// taken by a navigation stack to go back, it would take the release of Alt for a lone Alt.
    /// </remarks>
    public override void Open()
    {
        if (_altCombined)
        {
            return;
        }

        base.Open();
    }

    /// <summary>
    /// Applies the menus of the view to the menus of the system.
    /// </summary>
    /// <param name="menus">The menus of the view.</param>
    /// <param name="run">The function that runs the action of an item, then updates the interface.</param>
    public void ApplySystemMenus(IReadOnlyList<View> menus, Action<Action?> run)
    {
        _menus = menus;
        _run = run;
        if (_application is null)
        {
            MenuSync.Apply(SystemMenu.Items, menus, run);
            return;
        }

        MenuSync.Apply(SystemMenu.Items, ApplicationMenu.WithoutRoles(menus), run);
        _application.Apply(ApplicationMenu.Roles(menus), Application.Current?.Name ?? string.Empty, run);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is not { } window)
        {
            return;
        }

        // The handlers see the keys that other handlers took. The release of Alt is seen in the bubble phase, after the
        // access keys of Avalonia, which open the bar in the tunnel phase.
        _window = window;
        window.AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel, handledEventsToo: true);
        window.AddHandler(KeyUpEvent, OnWindowKeyUp, RoutingStrategies.Bubble, handledEventsToo: true);

        NativeMenu.SetMenu(window, SystemMenu);
        UsesSystemBar = NativeMenu.GetIsNativeMenuExported(window);
        IsVisible = !UsesSystemBar;

        // The items that have a role move to the application menu, which exists with the system bar only.
        if (UsesSystemBar && Application.Current is { } application)
        {
            _application = ApplicationMenu.TakeOver(NativeMenu.GetMenu(application));
        }

        if (_run is { } run)
        {
            ApplySystemMenus(_menus, run);
        }
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (e.RootVisual is TopLevel window && ReferenceEquals(NativeMenu.GetMenu(window), SystemMenu))
        {
            NativeMenu.SetMenu(window, null);
        }

        _application?.Restore();
        _application = null;
        UsesSystemBar = false;

        if (_window is { } attached)
        {
            attached.RemoveHandler(KeyDownEvent, OnWindowKeyDown);
            attached.RemoveHandler(KeyUpEvent, OnWindowKeyUp);
            _window = null;
        }

        _altCombined = false;
    }

    private static bool IsAlt(Key key) => key is Key.LeftAlt or Key.RightAlt;

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (IsAlt(e.Key))
        {
            // A held Alt repeats only until another key goes down; a new press also forgets a release the window missed.
            _altCombined = false;
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            _altCombined = true;
        }
    }

    private void OnWindowKeyUp(object? sender, KeyEventArgs e)
    {
        if (IsAlt(e.Key))
        {
            _altCombined = false;
        }
    }
}
