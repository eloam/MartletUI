// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using MartletUI.Views;

namespace MartletUI.Menus;

/// <summary>
/// Represents the menu bar of a window: drawn at the top of the window, or exported to the menu bar of the system when
/// the platform has one (macOS).
/// </summary>
/// <remarks>
/// The drawn bar and the system menus are both kept up to date; the platform decides which one shows. With the system
/// bar, the items that have a role (About, Settings, Quit) go to the application menu (<see cref="ApplicationMenu"/>).
/// </remarks>
internal sealed class MartletMenuBar : Menu
{
    private IReadOnlyList<View> _menus = [];
    private Action<Action?>? _run;
    private ApplicationMenu? _application;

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
    }
}
