// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.App;

/// <summary>
/// Represents the menu bar: drawn at the top of the window, or the system menu bar when the platform has one (macOS).
/// </summary>
/// <remarks>
/// Check marks, disabled items and lists follow the state, like the rest of the view. About and Quit have a role: on macOS,
/// they go to the application menu, as "About Martlet Todo" and "Quit Martlet Todo". The bar is a component of its own:
/// checking a task re-evaluates it (the "Purge" item), not the whole screen.
/// </remarks>
/// <param name="settings">The look chosen by the user.</param>
/// <param name="tasks">The tasks, for the File menu.</param>
/// <param name="showCounter">The binding that shows the counter card.</param>
/// <param name="showAbout">The binding that shows the About card.</param>
public sealed class AppMenu(AppSettings settings, TaskStore tasks, Binding<bool> showCounter, Binding<bool> showAbout) : Component
{
    // The step of Zoom In and Zoom Out, as the zoom shortcuts of the window (10 %).
    private const double ZoomStep = 0.1;

    /// <inheritdoc/>
    public override View Body =>
        MenuBar(
            Menu("&File",
                MenuItem("&New idea", tasks.SuggestAsync).Shortcut("Ctrl+N"),
                MenuItem("&Purge completed tasks", tasks.Purge).Shortcut("Ctrl+Shift+P").Enabled(tasks.HasDone),
                Divider(),
                MenuItem("&Quit", MartletApp.Quit).Shortcut("Ctrl+Q").Role(MenuRole.Quit)),
            Menu("&View",
                Menu("&Theme", [.. Themes.Families.Select(family =>
                    MenuItem(family.Name, () => settings.ThemeName = family.Name).Checked(settings.ThemeName == family.Name))]),
                Menu("&Appearance",
                    MenuItem("&System", () => settings.Scheme = null).Checked(settings.Scheme is null),
                    MenuItem("&Light", () => settings.Scheme = ColorScheme.Light).Checked(settings.Scheme == ColorScheme.Light),
                    MenuItem("&Dark", () => settings.Scheme = ColorScheme.Dark).Checked(settings.Scheme == ColorScheme.Dark)),
                // The title shows the zoom: Ctrl + and Ctrl − change it too, and the title follows.
                Menu($"&Zoom ({settings.Zoom:P0})",
                    MenuItem("Zoom &In", () => settings.Zoom += ZoomStep).Shortcut("Ctrl+="),
                    MenuItem("Zoom &Out", () => settings.Zoom -= ZoomStep).Shortcut("Ctrl+-"),
                    MenuItem("&Actual Size", () => settings.Zoom = 1).Shortcut("Ctrl+0")),
                Divider(),
                MenuItem("&Counter", showCounter).Shortcut("Ctrl+K")),
            Menu("&Help",
                MenuItem("&About", () => showAbout.Set(true)).Shortcut("F1").Role(MenuRole.About)));
}
