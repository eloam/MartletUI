// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI;

/// <summary>
/// Represents the settings of the window of an application: set only what differs from the defaults, through
/// <see cref="MartletAppBuilder.Window"/>.
/// </summary>
/// <example>
/// <code>
/// MartletApp.Run&lt;App&gt;(app =&gt;
/// {
///     app.Window.Title = "My app";
///     app.Window.Width = 1024;
/// });
/// </code>
/// </example>
public sealed class WindowSettings
{
    /// <summary>
    /// Gets or sets the title of the window.
    /// </summary>
    public string Title { get; set; } = "App";

    /// <summary>
    /// Gets or sets the initial width, in device-independent units.
    /// </summary>
    public int Width { get; set; } = 800;

    /// <summary>
    /// Gets or sets the initial height, in device-independent units.
    /// </summary>
    public int Height { get; set; } = 600;

    /// <summary>
    /// Gets or sets the minimum width, in device-independent units.
    /// </summary>
    public int MinWidth { get; set; } = 320;

    /// <summary>
    /// Gets or sets the minimum height, in device-independent units.
    /// </summary>
    public int MinHeight { get; set; } = 240;

    /// <summary>
    /// Gets or sets a value indicating whether the user can resize the window.
    /// </summary>
    public bool Resizable { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the window has no title bar and no border from the system.
    /// </summary>
    public bool Borderless { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the window starts maximized.
    /// </summary>
    public bool Maximized { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the window starts in full screen.
    /// </summary>
    public bool Fullscreen { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) zoom in, zoom out and restore the
    /// actual size of the interface.
    /// </summary>
    /// <remarks>
    /// The zoom itself is declared by the root view: <c>.Zoom(Bind.Zoom)</c> binds it to a state, which the shortcuts
    /// write. Without it, the shortcuts zoom the window from 100 %.
    /// </remarks>
    public bool ZoomShortcuts { get; set; } = true;
}
