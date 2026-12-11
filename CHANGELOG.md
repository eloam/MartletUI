# Changelog

The notable changes of each version of the `MartletUI` and `MartletUI.Core` packages. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the versions follow
[Semantic Versioning](https://semver.org/): until 1.0, a minor version (0.2, 0.3) can change the API.

## [0.2.0] - 2026-12-11

Lists and navigation: scrolling, lists of any length, screens that keep their state, toolbars and icons. This section
gives the changes since 0.1.0; the sections of the previews, below, detail what each of them brought.

### Added

- Scrolling and lists: `ScrollView` stacks its children and scrolls them ([Scrolling](docs/views.md#scrolling)), `List`
  builds only the rows in view ([Long lists](docs/views.md#long-lists)), and `.ScrollPosition(Bind.X)` reads and sets
  the row at an anchor ([Scroll position](docs/views.md#scroll-position)). `ScrollBarTheme` gives the look of the
  scroll bars.
- Navigation: `NavigationStack` shows a screen per value pushed and keeps the state of the screens it covers, with
  `NavigationLink`, `.Destination<T>(…)`, `Navigation.Back()`, the back keys and the back button of a mouse
  ([Navigation](docs/navigation.md)). A stack draws no header by itself: a screen shows its own, such as a toolbar.
- Zoom: `.Zoom(Bind.Zoom)` on the root view binds the zoom of the interface to a state, which the zoom shortcuts write
  ([Zoom](docs/windows-and-menus.md#zoom)).
- Asynchronous actions: `Button`, `MenuItem` and `.OnTap` take an action that receives a cancellation token, cancelled
  when the window closes ([Asynchronous code](docs/views.md#asynchronous-code)).
- Buttons take an icon before their text, or any view, as in SwiftUI
  ([Icons and buttons](docs/views.md#icons-and-buttons)): `Button("Delete", Icons.Trash, Delete)`,
  `Button(Icon(Icons.Trash), Delete)`, or the action then a block of views, `Button(Delete, () => { … })`. The content
  takes the color and the font of the style of the button. `NavigationLink` takes any view too, and a button template
  places it with `state.Content`.
- `Icon(icon)` shows an SVG icon (`Svg`), in the color and the size of the text around it, and `Label(title, icon)` puts
  a title after it. `.LabelStyle(…)` shows the icon alone, the title alone or both, for a label, a button or everything
  below a view. Their size and space come from `Theme.Icon` (`IconTheme`).
- A button exposes its text as its name to assistive technologies.
- `Toolbar(…)` is a bar of views, with an optional title in its center (`.Title("Tasks")`)
  ([Toolbars](docs/views.md#toolbars)).
- `ToolbarTheme` (`Theme.Toolbar`, `Theme.WithToolbar`): the look of every toolbar, as `ButtonTheme` for buttons.
  Colors, height, padding, spacing, border of each side, corners and title style; styles by name
  (`Theme.WithToolbarStyle`, `.Style("selection")`); a template. Each modifier of a toolbar replaces its part of the
  look.
- `DividerTheme` (`Theme.Divider`, `Theme.WithDivider`) and `TapTheme` (`Theme.Tap`, `Theme.WithTap`): the look of
  separators and of clickable views (`.OnTap`) changes as that of the other controls. `Theme.DividerColor`,
  `Theme.DividerThickness`, `Theme.HoverOverlay` and `Theme.PressedOverlay` remain, and read and write these parts.
- `FocusTheme` (`Theme.Focus`, `Theme.WithFocus`): the look of the ring that shows the keyboard focus.

### Changed

- A stack whose length is known measures the children that stretch (`Spacer()`, `.Grow()`, `.FillWidth()`) with their
  share of the space left by the others: a long text that grows now ends with "…" at the edge of its row instead of
  overflowing it.
- Scroll bars, those of text fields included, have our look instead of Fluent's.
- With two overloads, `LoadAsync()` and `LoadAsync(CancellationToken)`, passing `LoadAsync` to `Button`, `MenuItem` or
  `.OnTap` is now ambiguous (CS0121): write a lambda that calls the one you mean.
- Microsoft.Extensions.DependencyInjection and Microsoft.Extensions.Logging.Abstractions 11.0.1 (was 11.0.0).

### Removed

- **Breaking**: `WindowSettings.Zoom` (`app.Window.Zoom`). The initial zoom is the initial value of the bound state:

  ```csharp
  // Before
  MartletApp.Run<App>(app => app.Window.Zoom = 1.25);

  // After, in the root component
  [State] private partial double Zoom { get; set; } = 1.25;
  public override View Body => VStack(…).Zoom(Bind.Zoom);
  ```

- **Breaking**, since 0.2.0-preview.5: the bar that a navigation stack drew by itself, with `.NavigationTitle`,
  `Theme.NavigationBar`, `Theme.WithNavigationBar`, `NavigationBarTheme` and `NavigationBarState`. The header of a
  screen is now a view of the screen:

  ```csharp
  // Before
  VStack(TextField(todo.Bind.Title)).NavigationTitle(todo.Title)

  // After: a toolbar, or any views
  VStack(
      Toolbar(Button("‹ Tasks", Navigation.Back).Style(ButtonStyle.Ghost)).Title(todo.Title),
      TextField(todo.Bind.Title))
  ```

### Fixed

- A `ForEach` without a key function failed as soon as two of its items were equal. Equal items now fall back to their
  rank.
- A closed window is no longer kept in memory while an asynchronous action that it started runs on.
- A clickable view (`.OnTap`) pressed on its content, such as its text, lost its hover overlay instead of showing the
  pressed one.
- A button or a checkbox reached with Tab did not show that it had the focus. A ring in the look of the theme now
  surrounds it.
- Of two modifiers of the same kind, the last one did not always win: `.Style("success").Style(ButtonStyle.Ghost)`,
  `.Font("caption").Font(TextStyle.Title)` and `.Theme(exact).Theme("Sable")` kept the first one. The font or the theme
  of a view also gave way to that of its group when they were written differently.
- A `Divider` ignored `.Padding`, `.Border` and `.Radius`. With a template, a button and a text field ignored them, and
  `.Background`: they now go around the template, as those of a checkbox already did.
- A black text, or one in the color that its control inherits, changed color with the theme of the system.
- A view keyed by a text with a `/`, a `.` or a `~`, such as the path of a file, was taken for a child of another one:
  its `OnAppear` did not run.
- A component moved to another place of the view, or shown in two windows of which one closes, lost its access to
  `Themes`.
- The template of a control that gains a background or a padding, under the pointer for example, failed with "The
  control already has a visual parent".
- A component, or a view with `OnAppear`, in a template shown under the pointer did not appear, and stopped following
  its state.
- A view that a theme cannot display, such as a button whose template throws, stayed blank in the other themes.
- A `ForEach` in a `ForEach` in a menu is unfolded as in a stack, instead of failing the view.
- Of two menu items with the same shortcut, such as "Play" and "Pause", the one that is enabled runs.
- A color, a text style or a button style can have a number as its name, and `Color.Hex` throws `FormatException` for
  a text of any length.
- `base.Header();` in a view builder block called the method that overrides it, until the process ran out of stack. The
  analyzer reports it (MVU014): write `Show(base.Header());`. It also reports a view method with a private type in its
  parameters, whose generated code did not compile.
- In a view builder block, a view method could show the view of another one whose full name differs only by its
  punctuation, such as `A.B.Row` and `A_B.Row`.
- The generated code did not compile for a state or a parameter named by a keyword (`@event`), for a private state of a
  private type beside public states, for a view method that takes a span or belongs to an interface with static abstract
  members, and for two view methods that differ only by the number of their type parameters.
- Since 0.2.0-preview.5: a short `List` did not show the rows added to it, and a list whose first rows are shorter than
  the others left rows out. A list now always fills its view. A view method called in a row of a `List` did not follow
  `Refresh()`.

### Known limitations

- No modal sheets or context menu declared in the view yet: they come in 0.3, with the input controls
  ([roadmap](ROADMAP.md)).
- No multiline text, images, embedded fonts, animations or accessibility yet.
- An icon has one color, and only the shapes of its SVG are drawn
  ([Icons and buttons](docs/views.md#icons-and-buttons)).
- Each evaluation of the parent of a list computes the key of every item: 11 to 17 ms for 10,000 items.
- Opened menus keep the look of the Fluent theme of Avalonia: `MenuTheme` styles the drawn menu bar only.
- The theme and the zoom chosen by the user are not saved.
- MVU010 reports an `init` property that a view reads, although it changes only at construction.
- A view block that uses code written by another source generator loses its views without an error: read the value in
  a local variable before the block.
- Linux is verified on a virtual X server (Xvfb), not yet on a real screen (X11 or Wayland).

## [0.2.0-preview.5] - 2026-12-10

The fifth preview of 0.2: navigation.

### Added

- `Button`, `MenuItem` and `.OnTap` take an asynchronous action that receives a cancellation token, cancelled when the
  window closes ([Asynchronous code](docs/views.md#asynchronous-code)):
  `Button("Load", async cancellation => Items = await api.GetItemsAsync(cancellation))`. A method whose only parameter
  is a token, optional or not, receives it too: `Button("Load", store.LoadAsync)`. The `OperationCanceledException`
  that follows is not reported.
- `NavigationStack(root)` shows the root, then one screen per value pushed, the last one on top
  ([Navigation](docs/navigation.md)). `NavigationLink(label, value)` or `.NavigationLink(value)` pushes a value, and
  `Navigation.Push`, `Navigation.Back()` and `Navigation.BackToRoot()` act from any action, on the stack above its
  control, also after an `await`: no path is passed by hand. The stack keeps its path across updates and hot reload.
- `.Destination<T>(…)` draws the screens of the values of type `T`, or of a type derived from it
  ([Several kinds of screens](docs/navigation.md#several-kinds-of-screens)). A destination that returns a view is
  computed like a `ForEach` row; one that returns a component creates the screen once per entry, which keeps its state
  until the entry leaves the path. A value that no destination draws shows an error in place of its screen.
- `NavigationStack(Path, root)` takes a `StateList` path that the application owns, reads and saves
  ([A path of the application](docs/navigation.md#a-path-of-the-application)); `NavigationStack(Path, root,
  destination)` adds the destination in one call. Pushing and going back read the path without computing the view that
  declares the stack.
- A covered screen is kept and hidden: it keeps its controls, scroll position and state, and follows its state. Its
  `.OnDisappear` actions run and its tasks are cancelled when it is covered; its `.OnAppear` actions run, its tasks
  start again and its focus comes back when it is on top again.
- `.NavigationTitle("Details")` names a screen of a navigation stack, which draws a bar above the screen on top: a back
  button labeled with the title of the screen below, then the title. Its look comes from `Theme.NavigationBar`
  (`NavigationBarTheme`). 0.2.0 removes this bar.
- Alt+←, Cmd+[ on macOS and the back button of a mouse go back in the innermost visible navigation stack
  ([Going back](docs/navigation.md#going-back)). A key that the focused text field uses stays with the field.
- The sample app opens a task in a screen of its own, where its title is edited, checked or deleted: a link on each row
  opens it, and Delete goes back with `Navigation.Back()`.

### Changed

- With two overloads, `LoadAsync()` and `LoadAsync(CancellationToken)`, passing `LoadAsync` to `Button`, `MenuItem` or
  `.OnTap` is now ambiguous (CS0121): write a lambda that calls the one you mean.
- Microsoft.Extensions.DependencyInjection and Microsoft.Extensions.Logging.Abstractions 11.0.1 (was 11.0.0).

### Fixed

- A closed window is no longer kept in memory while an asynchronous action that it started runs on.

### Known limitations

- Those of 0.2.0-preview.4 remain.

## [0.2.0-preview.4] - 2026-12-07

The fourth preview of 0.2: the scroll position and the zoom, bound to a state.

### Added

- `.ScrollPosition(Bind.X)` on a `List` or a `ScrollView` binds the key of the row at an anchor to a state, as
  `scrollPosition(id:anchor:)` in SwiftUI ([Scroll position](docs/views.md#scroll-position)): scrolling writes the key
  once per row, and setting the key scrolls to its row, built first if it was out of view. The anchor is `Align.Start`
  (the default), `Align.Center` or `Align.End`. Scrolling does not compute the view that declares the list again.
- `.Zoom(Bind.Zoom)` on the root view binds the zoom of the interface to a state, as the theme is declared by the
  view ([Zoom](docs/windows-and-menus.md#zoom)): Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) write the state, and setting
  it zooms the window, without computing the root view again. A value outside 0.5–3 zooms to the nearest bound, which
  is written back to the state. `.Zoom(1.25)` fixes the zoom, and the shortcuts do nothing.
- A menu item that declares a zoom shortcut (`.Shortcut("Ctrl+=")`) takes it over from the window.

### Removed

- **Breaking**: `WindowSettings.Zoom` (`app.Window.Zoom`). The initial zoom is the initial value of the state bound by
  `.Zoom(Bind.Zoom)`: see 0.2.0.

### Fixed

- Tab from the last row in view of a `List` left the list, and once rows were recycled, Shift+Tab could jump to rows
  below. Tab now goes to the next row with a tab stop, built and brought into view.
- An arrow key in a `List` scrolled it to its end without moving the focus. The arrow keys are now left to the controls
  of the rows, as in a stack.
- A list nested in a row of another list no longer makes the outer list keep the wrong row built for the focus.

### Known limitations

- Those of 0.2.0-preview.3 remain, apart from the keyboard in lists.

## [0.2.0-preview.3] - 2026-12-06

The third preview of 0.2: long lists.

### Added

- `List`, which scrolls its rows and builds only those in view, as `List` in SwiftUI and `LazyColumn` in Compose: about
  fifteen rows for 10,000 items ([Long lists](docs/views.md#long-lists)). Its children come as arguments or as a block,
  or from items with a row function and an optional key, with the axis as an optional first argument; `.Spacing(…)` and
  `.Alignment(…)` work as on a stack.
- Each row of a list keeps its key, its scope and its lifecycle: a change to an item re-evaluates its row only, a row
  that scrolls out of view runs its `.OnDisappear` and cancels its `.Task`, and the row that has the focus stays built.
- A `List` inside a `ScrollView` still builds only the rows in view of the scroll view.

### Known limitations

- Each evaluation of the parent of a list computes the key of every item: 11 to 17 ms for 10,000 items.
- Tab and the arrow keys between the rows of a list are not verified yet.
- The other limitations of 0.1.0 remain, apart from scrolling.

## [0.2.0-preview.2] - 2026-12-05

The second preview of 0.2: scrolling.

### Added

- `ScrollView`, which stacks its children like `VStack` and scrolls them when they do not fit, as in SwiftUI
  ([Scrolling](docs/views.md#scrolling)). Its children come as arguments or as a block, with `Axis.Horizontal` as an
  optional first argument; `.Spacing(…)` and `.Alignment(…)` work as on a stack.
- `ScrollBarTheme` (`Theme.ScrollBar`, `Theme.WithScrollBar`): the colors of the thumb at rest, on hover and while
  dragged, the track, the thickness, the thickness while hidden, the minimum length of the thumb, the radius, and
  whether the bars hide ([Theming](docs/theming.md)).

### Changed

- A stack whose length is known measures the children that stretch (`Spacer()`, `.Grow()`, `.FillWidth()`) with their
  share of the space left by the others, as SwiftUI does: a long text that grows now ends with "…" at the edge of its
  row instead of overflowing it.
- Scroll bars, those of text fields included, have our look instead of Fluent's: they float over the content and stay
  thin until the pointer rests on them. The Fluent theme remains for the window and the opened menus.

### Known limitations

- No lazy list yet: `ScrollView(ForEach(…))` builds every row.
- The other limitations of 0.1.0 remain, apart from scrolling.

## [0.2.0-preview.1] - 2026-12-04

The first preview of 0.2.

### Fixed

- A `ForEach` without a key function, over items that are not `IIdentifiable`, failed as soon as two items were equal
  (two equal strings, a structure without `ToString`, the same object twice): the list showed its previous content, or
  its error in Debug. The item now identifies its row, and equal items fall back to their rank. A key function or an
  identifier must still be unique.

## [0.1.0] - 2026-12-04

The first version, to try the framework in real applications. Its API can still change in 0.2.

### Added

- Diagnostic MVU019: a binding converted to text (`Text($"{Bind.Count}")`) shows the name of its type instead of the
  value. The code fix "Read the value" writes the property instead.
- The framework is tested on .NET 11 as well as .NET 10. The packages still target .NET 10, which .NET 11 applications
  use.

### Changed

- Avalonia 12.2.1 (was 12.1.6).
- Microsoft.Extensions.DependencyInjection and Microsoft.Extensions.Logging.Abstractions 11.0.0 (was 10.0.0).
- The generators, the analyzers and the code fixes are built against Roslyn 5.0 (was 4.14), the compiler of the .NET
  10.0.100 SDK, the oldest SDK that the packages support.

### Known limitations

- No `ScrollView` or virtualized list yet: content taller than the window is cut off. They come in 0.2, with
  navigation and a context menu declared in the view ([roadmap](ROADMAP.md)).
- No multiline text, images, embedded fonts, animations or accessibility yet.
- Opened menus keep the look of the Fluent theme of Avalonia: `MenuTheme` styles the drawn menu bar only.
- The theme chosen by the user is not saved.
- MVU010 reports an `init` property that a view reads, although it changes only at construction.
- A view block that uses code written by another source generator loses its views without an error: read the value in
  a local variable before the block.
- Linux is verified on a virtual X server (Xvfb), not yet on a real screen (X11 or Wayland).

## [0.1.0-preview.1] - 2026-12-03

The first preview: components and `[State]` with generated bindings, view builder blocks, fine-grained updates, themes
and control templates, menu bars, the lifecycle of views (`.OnAppear`, `.OnDisappear`, `.Task`), the application
builder with dependency injection, the diagnostics MVU001 to MVU018 with their code fixes, and hot reload.

[0.2.0]: https://github.com/eloam/MartletUI/compare/v0.1.0...v0.2.0
[0.2.0-preview.5]: https://github.com/eloam/MartletUI/compare/v0.2.0-preview.4...v0.2.0-preview.5
[0.2.0-preview.4]: https://github.com/eloam/MartletUI/compare/v0.2.0-preview.3...v0.2.0-preview.4
[0.2.0-preview.3]: https://github.com/eloam/MartletUI/compare/v0.2.0-preview.2...v0.2.0-preview.3
[0.2.0-preview.2]: https://github.com/eloam/MartletUI/compare/v0.2.0-preview.1...v0.2.0-preview.2
[0.2.0-preview.1]: https://github.com/eloam/MartletUI/compare/v0.1.0...v0.2.0-preview.1
[0.1.0]: https://github.com/eloam/MartletUI/compare/v0.1.0-preview.1...v0.1.0
[0.1.0-preview.1]: https://github.com/eloam/MartletUI/tree/v0.1.0-preview.1
