// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.Hosting;
using MartletUI.Views;

namespace MartletUI.Menus;

/// <summary>
/// Places the menu items that have a role (About, Settings, Quit) in the application menu of macOS, the menu named after
/// the application, instead of the menus of the window.
/// </summary>
/// <remarks>
/// Avalonia gives the application menu its standard items: About Avalonia, Services, Hide, Hide Others, Show All and
/// Quit. The items of the view replace About Avalonia and Quit; the others keep their native behavior.
/// </remarks>
internal sealed class ApplicationMenu
{
    // The shortcuts that macOS users expect for these roles, when the view gives none.
    private static readonly Primitives.KeyGesture s_settingsGesture = new(Primitives.KeyCode.Comma, Primitives.KeyModifiers.Ctrl);
    private static readonly Primitives.KeyGesture s_quitGesture = new(Primitives.KeyCode.Q, Primitives.KeyModifiers.Ctrl);

    private readonly NativeMenu _menu;
    private readonly NativeMenuItemBase[] _defaults;
    private readonly Dictionary<MenuRole, MartletNativeMenuItem> _items = [];

    private ApplicationMenu(NativeMenu menu, NativeMenuItemBase[] defaults)
    {
        _menu = menu;
        _defaults = defaults;
    }

    /// <summary>
    /// Takes over the application menu that Avalonia built, if it has its standard layout.
    /// </summary>
    /// <param name="menu">The application menu, or <see langword="null"/> where the platform has none.</param>
    /// <returns>The application menu, or <see langword="null"/> if the items with a role must stay in their menus.</returns>
    public static ApplicationMenu? TakeOver(NativeMenu? menu) =>
        menu is not null && StandardItems(menu.Items) is { } defaults ? new ApplicationMenu(menu, defaults) : null;

    /// <summary>
    /// Removes the items that have a role from menus, with the separators left at the start, at the end or doubled, and
    /// the menus left empty (a Help menu that held only About).
    /// </summary>
    /// <param name="entries">The menus, or the items of a menu.</param>
    /// <returns>The entries without the items that have a role.</returns>
    public static IReadOnlyList<View> WithoutRoles(IReadOnlyList<View> entries)
    {
        var kept = new List<View>(entries.Count);
        foreach (View entry in entries)
        {
            switch (entry)
            {
                case MenuItemView { Role: not MenuRole.None }:
                    continue;
                case DividerView when kept.Count == 0 || kept[^1] is DividerView:
                    continue;
                case MenuView menu:
                    IReadOnlyList<View> items = WithoutRoles(menu.Items);
                    if (items.Count > 0 || menu.Items.Count == 0)
                    {
                        kept.Add(menu with { Items = items });
                    }

                    break;
                default:
                    kept.Add(entry);
                    break;
            }
        }

        if (kept.Count > 0 && kept[^1] is DividerView)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return kept;
    }

    /// <summary>
    /// Finds the items that have a role in menus, at any depth; the first item of each role wins.
    /// </summary>
    /// <param name="entries">The menus, or the items of a menu.</param>
    /// <returns>The items by role.</returns>
    public static Dictionary<MenuRole, MenuItemView> Roles(IReadOnlyList<View> entries)
    {
        var roles = new Dictionary<MenuRole, MenuItemView>();
        Collect(entries, roles);
        return roles;
    }

    /// <summary>
    /// Applies the items that have a role to the application menu, around its standard items.
    /// </summary>
    /// <param name="roles">The items by role.</param>
    /// <param name="applicationName">The name of the application, written after "About" and "Quit".</param>
    /// <param name="run">The function that runs the action of an item, then updates the interface.</param>
    public void Apply(Dictionary<MenuRole, MenuItemView> roles, string applicationName, Action<Action?> run)
    {
        List<NativeMenuItemBase> items = [];
        foreach (MenuRole role in (ReadOnlySpan<MenuRole>)[MenuRole.About, MenuRole.Settings])
        {
            if (roles.TryGetValue(role, out MenuItemView? entry))
            {
                items.Add(Item(role, entry, applicationName, run));
            }
        }

        // Services, Hide, Hide Others and Show All, between their separators; then Quit.
        items.AddRange(items.Count > 0 ? _defaults[1..^1] : _defaults[2..^1]);
        items.Add(roles.TryGetValue(MenuRole.Quit, out MenuItemView? quit) ? Item(MenuRole.Quit, quit, applicationName, run) : _defaults[^1]);
        Replace(items);
    }

    /// <summary>
    /// Gives the application menu back its standard items, when the window that declared the items closes.
    /// </summary>
    public void Restore() => Replace(_defaults);

    // Avalonia 12 builds the application menu of macOS with About first, followed by a separator, and Quit last
    // (checked on macOS with Avalonia 12.1.6). Another layout is left as it is, and the items keep their menus.
    private static NativeMenuItemBase[]? StandardItems(IList<NativeMenuItemBase> items) =>
        items.Count >= 3 && items[0] is NativeMenuItem && items[1] is NativeMenuItemSeparator && items[^1] is NativeMenuItem
            ? [.. items]
            : null;

    private static void Collect(IReadOnlyList<View> entries, Dictionary<MenuRole, MenuItemView> roles)
    {
        foreach (View entry in entries)
        {
            if (entry is MenuItemView { Role: not MenuRole.None } item)
            {
                roles.TryAdd(item.Role, item);
            }
            else if (entry is MenuView menu)
            {
                Collect(menu.Items, roles);
            }
        }
    }

    // About and Quit are followed by the name of the application, as macOS writes them: "About Martlet Todo".
    private MartletNativeMenuItem Item(MenuRole role, MenuItemView entry, string applicationName, Action<Action?> run)
    {
        _items.TryGetValue(role, out MartletNativeMenuItem? existing);
        MartletNativeMenuItem item = MenuSync.NativeItem(existing, run, item =>
        {
            string label = Mnemonics.Parse(entry.Label).Text;
            item.Header = role == MenuRole.Settings ? label : $"{label.TrimEnd('…', '.')} {applicationName}";
            item.Entry = entry;
            Primitives.KeyGesture? gesture = entry.Gesture ?? role switch
            {
                MenuRole.Settings => s_settingsGesture,
                MenuRole.Quit => s_quitGesture,
                _ => null,
            };
            item.Gesture = gesture is { } shortcut ? KeyMap.ToGesture(shortcut) : null;
            item.IsEnabled = entry.IsEnabled;
        });
        _items[role] = item;
        return item;
    }

    // Changes only the items that differ, so that the system rebuilds as little as possible.
    private void Replace(IReadOnlyList<NativeMenuItemBase> items)
    {
        if (_menu.Items.SequenceEqual(items))
        {
            return;
        }

        _menu.Items.Clear();
        foreach (NativeMenuItemBase item in items)
        {
            _menu.Items.Add(item);
        }
    }
}
