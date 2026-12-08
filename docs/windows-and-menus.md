# Windows and menus

## Starting the application

```csharp
MartletApp.Run<App>();
```

The application is configured in one lambda, as in ASP.NET Core: set only what differs from the defaults.

```csharp
MartletApp.Run<App>(app =>
{
    app.Name = "My App";        // shown by the system: the application menu of macOS; by default, <Product> of the project
    app.Themes = new() { { "Standard", Theme.Light, Theme.Dark }, { "Sable", sable, sableNight } };
    app.ShowErrors = true;      // a view that throws shows its error in its place; by default, in Debug builds

    app.Window.Title = "My app";
    app.Window.Width = 1024;    // also Height, MinWidth, MinHeight
    app.Window.Resizable = true;  // also Borderless, Maximized, Fullscreen
    app.Window.ZoomShortcuts = true;  // Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) zoom the interface (see Zoom)

    app.Services.AddSingleton<TaskStore>();   // dependency injection of .NET
    app.OnError(error => Log(error));         // the errors that the application does not catch
});
```

## Services

`app.Services` is the `IServiceCollection` of `Microsoft.Extensions.DependencyInjection`, as in ASP.NET Core: the libraries
of .NET plug in as they are (`AddHttpClient`, `AddLogging`, `AddDbContext`). The root component is created by the
container, so its constructor receives the services; it gives its children what they need:

```csharp
public sealed partial class App(TaskStore tasks) : Component
{
    private readonly TodoList _list = new(tasks);

    public override View Body => VStack(_list);
}
```

The container is disposed when the window closes, with the services that it created (`IDisposable` and
`IAsyncDisposable`). A test creates the root itself: `new App(new TaskStore())`.

> [!NOTE]
> To publish a trimmed application (`<PublishTrimmed>true</PublishTrimmed>`), set the publish options in the project
> file: passed on the command line, they also apply to the generators of the framework, and the publish fails.

- `MartletApp.Quit()` closes the application, for example from a **Quit** menu item.
- `Theme.WithFont("Inter")` names a font installed on the system.
- When idle, the window does no layout work: it only works when some state changes.

## Zoom

The root view declares the zoom of the interface, as it declares its theme: bind it to a state, and the application can
show it, change it from a menu or a toolbar, and save it.

```csharp
public sealed partial class App : Component
{
    [State] private partial double Zoom { get; set; } = 1;

    public override View Body =>
        VStack(
                MenuBar(
                    Menu("&View",
                        Menu($"&Zoom ({Zoom:P0})",
                            MenuItem("Zoom &In", () => Zoom += 0.1).Shortcut("Ctrl+="),
                            MenuItem("Zoom &Out", () => Zoom -= 0.1).Shortcut("Ctrl+-"),
                            MenuItem("&Actual Size", () => Zoom = 1).Shortcut("Ctrl+0")))),
                Content())
            .Zoom(Bind.Zoom);
}
```

- 1 is 100 %, on top of the scale factor of the display, from 0.5 to 3. The layout is computed again at the new size,
  and text stays sharp.
- Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) write the state, in steps of 10 %. A menu item that declares one of these
  shortcuts takes it over, as Zoom In does above for Ctrl+=.
- A value outside 0.5–3 zooms to the nearest bound, which is written back to the state: `Zoom += 0.1` at 300 % stays
  at 3. A value that is not a number counts as 1.
- `.Zoom(1.25)` fixes the zoom: the shortcuts do nothing, and `.Zoom(1)` turns zooming off.
  `app.Window.ZoomShortcuts = false` turns the shortcuts off and leaves the zoom to the code.
- Without `.Zoom`, the shortcuts still zoom the window, from 100 %; the application cannot read that zoom.
- Only the root view zooms the window: the view that the `Body` of the root component returns, or a component that it
  returns. On another view, `.Zoom` is reported as an error (`app.OnError`) and ignored.
- The zoom is your state: to keep it from one run to the next, save and load it like any other setting.

## Menu bar

The menu bar is declared in the `Body`, like any view: check marks, disabled items and lists follow the state.

```csharp
MenuBar(
    Menu("&File",
        MenuItem("&New", New).Shortcut("Ctrl+N"),
        MenuItem("&Save", Save).Shortcut("Ctrl+S").Enabled(IsDirty),
        Divider(),
        Menu("Open &recent", ForEach(recent, f => MenuItem(f.Name, () => Open(f)))),
        MenuItem("&Quit", MartletApp.Quit).Shortcut("Ctrl+Q").Role(MenuRole.Quit)),
    Menu("&View",
        MenuItem("&Dark mode", Bind.DarkMode),                          // check mark bound to a state
        MenuItem("&Light", () => Scheme = Light).Checked(Scheme == Light)),
    Menu("&Help",
        MenuItem("&About", ShowAbout).Role(MenuRole.About)))
```

- `&` marks the access key (Alt+F opens **File**); `&&` displays an ampersand. Alt pressed and released alone opens the
  drawn bar; released after another key (Alt+← to go back), it leaves the bar closed.
- Shortcuts (`"Ctrl+Shift+S"`, `"F5"`, `"Alt+F4"`) work with the menus closed. On macOS, `Ctrl` means Cmd.
  While typing in a field, a shortcut without Ctrl, Alt, Cmd or a function key (`"P"`) leaves the letter to the field.
  A navigation stack leaves to the menu bar a back key that an item declares (`"Alt+Left"`)
  ([Going back](navigation.md#going-back)).
- **Nothing to choose**: on macOS, the menus go to the system menu bar at the top of the screen and take no space in
  the window; elsewhere, the bar is drawn at the top of the window with the colors of the theme
  (`Theme.WithMenu(m => m with { BarBackground = …, BarPadding = … })`).
- **Roles**: `.Role(MenuRole.About)`, `MenuRole.Settings` and `MenuRole.Quit` let the system place an item. On macOS, they
  go to the application menu, the one named after the application (`app.Name`): "About My App",
  "Settings…" (Cmd+, by default) and "Quit My App" (Cmd+Q by default), around the standard items of macOS (Services,
  Hide, Hide Others, Show All). A menu that held only such items, such as a Help menu with About, disappears from the
  bar. On Windows and Linux, the items stay where the view declares them. The label of the item is kept: "&About"
  becomes "About My App", "&À propos de" becomes "À propos de My App".
- Text fields have a cut / copy / paste context menu whose labels come from the theme (`TextFieldTheme.EditMenu`).

> [!NOTE]
> Open menus still use Avalonia's look (the Fluent theme), not yet the colors of your theme.
