// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Specifies the role of a menu item that the system places itself: on macOS, in the application menu.
/// </summary>
/// <remarks>
/// On Windows and Linux, an item keeps the place where the view declares it, whatever its role.
/// </remarks>
public enum MenuRole
{
    /// <summary>
    /// An item without a particular role, which stays in its menu.
    /// </summary>
    None,

    /// <summary>
    /// The item that tells about the application: "About Martlet Todo" in the application menu of macOS.
    /// </summary>
    About,

    /// <summary>
    /// The item that opens the settings: in the application menu of macOS, with the shortcut Cmd+, by default.
    /// </summary>
    Settings,

    /// <summary>
    /// The item that quits the application: "Quit Martlet Todo" in the application menu of macOS, with the shortcut
    /// Cmd+Q by default.
    /// </summary>
    Quit,
}
