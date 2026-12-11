// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;

namespace MartletUI.Views;

/// <summary>
/// Finds the shortcuts of a menu bar, active even when the menus are closed.
/// </summary>
internal static class MenuShortcuts
{
    /// <summary>
    /// Returns the item of the bar (menus and submenus included) that answers a key.
    /// </summary>
    /// <remarks>
    /// While text is being typed, only shortcuts with Ctrl, Alt, Cmd or a function key apply: a plain letter remains a
    /// typed letter. An enabled item comes before a disabled one with the same shortcut, such as "Play" and "Pause".
    /// </remarks>
    /// <param name="bar">The menu bar.</param>
    /// <param name="key">The pressed key.</param>
    /// <param name="modifiers">The modifier keys held.</param>
    /// <param name="editingText">A value indicating whether a text field has the focus.</param>
    /// <returns>The item whose shortcut matches, or <see langword="null"/>.</returns>
    public static MenuItemView? Find(MenuBarView bar, KeyCode key, KeyModifiers modifiers, bool editingText)
    {
        var items = Matching(bar.Menus, key, modifiers, editingText).ToList();
        return items.Find(item => item.IsEnabled) ?? items.FirstOrDefault();
    }

    private static IEnumerable<MenuItemView> Matching(
        IEnumerable<View> entries, KeyCode key, KeyModifiers modifiers, bool editingText) =>
        entries.SelectMany(entry => entry switch
        {
            MenuItemView { Gesture: { } gesture } item
                when gesture.Matches(key, modifiers) && (!editingText || gesture.IsCommand) => [item],
            MenuView menu => Matching(menu.Items, key, modifiers, editingText),
            _ => [],
        });
}
