// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Settings;

/// <summary>
/// Represents the look chosen by the user (theme, mode, zoom): shared state, read and changed by the header, the menu bar and the root view.
/// </summary>
/// <remarks>
/// The chosen theme is state like any other: the views derive from it, nothing is called to apply it. An object with
/// <c>[State]</c> properties, given to the views that need it, shares state between components without a global.
/// </remarks>
public sealed partial class AppSettings
{
    /// <summary>
    /// Gets or sets the name of the chosen theme family.
    /// </summary>
    [State]
    public partial string ThemeName { get; set; } = DemoThemes.StandardFamily;

    /// <summary>
    /// Gets or sets the forced color scheme, or <see langword="null"/> to follow the system.
    /// </summary>
    [State]
    public partial ColorScheme? Scheme { get; set; }

    /// <summary>
    /// Gets or sets the zoom of the interface, which the root view binds; 1 is 100 %. Ctrl + / Ctrl − / Ctrl 0 and the
    /// View menu change it.
    /// </summary>
    [State]
    public partial double Zoom { get; set; } = 1;
}
