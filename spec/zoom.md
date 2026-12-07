# Interface zoom

- **Status**: Implemented
- **Date**: 2026-12-07 (accepted and implemented the same day)
- **Spike**: not needed: the zoom already works (`LayoutTransformControl` in `MartletHost`); what changes is who holds
  its value.

## Summary

Let an application read and change the zoom of its interface while it runs, declared in the view as the theme is:
`.Zoom(Bind.Zoom)` on the root view binds the zoom to a state. Ctrl + / Ctrl − / Ctrl 0 write that state, and setting
the state zooms the window.

```csharp
public sealed partial class App : Component
{
    [State] private partial double Zoom { get; set; } = 1;

    public override View Body =>
        VStack(
                HStack(
                    Button("−", () => Zoom -= 0.1),
                    Text($"{Zoom:P0}"),
                    Button("+", () => Zoom += 0.1)),
                Content())
            .Zoom(Bind.Zoom);
}
```

## Motivation

Today the zoom belongs to the window, out of reach of the code:

```csharp
MartletApp.Run<App>(app => app.Window.Zoom = 1.25);   // the initial zoom, nothing more
```

- **No zoom commands**: a View menu cannot offer "Zoom In", "Zoom Out" and "Actual Size", nor a toolbar its buttons:
  the live value is `MartletHost.Zoom`, which is internal.
- **No zoom shown**: a status bar cannot show "125 %", nor learn that Ctrl + changed it.
- **No zoom saved**: the zoom the user chose is lost when the application closes.

Setting it by a call (`MartletApp.Zoom = 1.25`) would bring back what was rejected for the theme (`Themes.Select`): the
view would no longer say how it is displayed.

## Detailed design

### API

```csharp
public static class Modifiers
{
    public static T Zoom<T>(this T view, Binding<double> zoom) where T : View;  // the shortcuts write the state
    public static T Zoom<T>(this T view, double zoom) where T : View;           // fixed: the shortcuts do nothing
}

public static class ComponentModifiers
{
    public static View Zoom(this Component component, Binding<double> zoom);
    public static View Zoom(this Component component, double zoom);
}
```

- 1 is 100 %, on top of the scale factor of the display, from 0.5 to 3 as today. The layout is computed again at the new
  size and text stays sharp (Avalonia's `LayoutTransformControl`, as today).
- The value is an internal property of `View` (not named `Zoom`, which would hide the modifier), copied by
  `ViewProps.CopyFrom` and `ViewProps.Inherit` like the others.

### The root view only

The zoom is that of the window: `.Zoom` goes on the root view, the view that the `Body` of the root component returns,
the one whose theme already gives the window its background. A component returned by that `Body` works too
(`Body => new Shell().Zoom(Bind.Zoom)`).

On any other view, `.Zoom` is reported once as an error (`app.OnError`, or the standard error output), and the view is
shown without zoom:

```
The modifier '.Zoom' applies only to the root view, the one that the 'Body' of the root component returns. Move it there.
```

Root only is the narrow choice that can widen: zooming any subtree (a document, a canvas) can come later without
breaking an application; going back from any subtree to the root only could not (see [Alternatives](#alternatives)).

### Reading and writing the binding

The same two-way pattern as `.ScrollPosition(Bind.X)`:

- **Reading**: the host reads the binding in a scope of its own, as the drawing of a canvas: a new value, set on any
  thread, zooms the window without computing the root `Body` again. The binding is read at the first update, before the
  first frame: a window that starts at 125 % never shows at 100 %.
- **Writing**: Ctrl + (and Ctrl =) adds 0.1, rounded to a tenth as today, Ctrl − subtracts 0.1, Ctrl 0 writes 1. Each
  write runs as an action, so the views that show the zoom update with it.
- **Clamping**: a value outside 0.5–3 zooms to the nearest bound, and the bound is written back to the state, after the
  update (a `Body` never writes state). `Zoom += 0.1` at 300 % stays at 3, so the next `Zoom -= 0.1` shows 290 % at once
  and a "300 %" label tells the truth. A value that is not a number counts as 1 and is written back the same way.
- **Fixed value**: `.Zoom(1.25)` zooms to 125 % and the shortcuts do nothing: there is nothing to write. `.Zoom(1)`
  turns zooming off.
- **No modifier**: the shortcuts zoom the window as today, with a value of the host that starts at 1; the application
  cannot read it.

### Menus take the shortcuts over

A menu item whose shortcut is a zoom gesture takes it over: `MenuItem("Zoom &In", ZoomIn).Shortcut("Ctrl+=")` runs
`ZoomIn`, and the host does not zoom as well. The drawn bar already runs its shortcuts first; with the system bar of
macOS, the system runs the item, and the host checks the bar before zooming, so that a key the window also receives does
not zoom twice.

```csharp
Menu("&View",
    Menu($"&Zoom ({settings.Zoom:P0})",
        MenuItem("Zoom &In", () => settings.Zoom += 0.1).Shortcut("Ctrl+="),
        MenuItem("Zoom &Out", () => settings.Zoom -= 0.1).Shortcut("Ctrl+-"),
        MenuItem("&Actual Size", () => settings.Zoom = 1).Shortcut("Ctrl+0")))
```

### Window settings

- `app.Window.Zoom` is removed: the initial zoom is the initial value of the state, or the fixed value. Keeping it would
  give two ways to set the same value. It is a breaking change, declared for package validation
  (`CompatibilitySuppressions.xml`) and in the changelog:

  ```csharp
  // Before
  MartletApp.Run<App>(app => app.Window.Zoom = 1.25);

  // After
  [State] private partial double Zoom { get; set; } = 1.25;
  public override View Body => VStack(…).Zoom(Bind.Zoom);
  ```

- `app.Window.ZoomShortcuts` stays: it says whether the keyboard zooms, not what the zoom is, and it applies with or
  without the modifier. With `false`, a bound zoom changes only through the application's code.

### Precedents

- **Compose**: `CompositionLocalProvider(LocalDensity provides Density(LocalDensity.current.density * 1.25f))`
  scales a subtree. The value lives in the composition, not behind a call; the application provides it and nothing
  writes it back.
- **SwiftUI**: `.dynamicTypeSize(.xxLarge)` sets the text size of a branch,
  `.dynamicTypeSize(...DynamicTypeSize.xxxLarge)` limits it to a range, and `@Environment(\.dynamicTypeSize)` reads it.
  Text only, and the user's setting comes from the system.
- **Browsers**: Ctrl + zooms the page; the page can neither read nor set it.

Martlet keeps the declaration in the view from both, and adds the two-way binding of its own controls
(`TextField(Bind.Name)`, `.ScrollPosition(Bind.X)`): the shortcuts belong to the framework, so they write the state of
the application instead of an environment value that it would have to read.

### Delivery

One lot: the modifiers and the host (`Reconciler.RootZoom`, next to `RootTheme`), then headless tests (the shortcuts
write the state, a new state zooms without evaluating the root `Body`, clamping written back once, a fixed value, the
modifier on a component, `.Zoom` on another view reported once, a menu item that takes a zoom shortcut over); the
sample app (a Zoom submenu in its View menu, the zoom in `AppSettings`); `docs/windows-and-menus.md`, the README, the
changelog.

## Strengths

- **Declared in the view**, as the theme: the root says how it is displayed, and the value is the application's
  state, which it can show, change and save.
- **The common case in one line**: `.Zoom(Bind.Zoom)`; and nothing at all for today's behavior.
- **Nothing new underneath**: the same transform, bounds and shortcuts; the host only reads and writes a binding.
- **Zooming costs no `Body`**: the binding is read in its own scope.

## Weaknesses

- **Root only**: the zoom of a document or a canvas (a word processor, a drawing app) is not covered, and `.Zoom` on
  another view is an error at run time, not at compile time: an analyzer cannot know which view is the root.
- **Breaking change**: `app.Window.Zoom` goes, and two lines replace one.
- **Two places**: the value in the view, the shortcut switch in `app.Window`.
- **The step is the application's**: a "Zoom In" item adds what it wants, and `Zoom += 0.1` accumulates rounding
  (1.2000000000000002), which `{Zoom:P0}` hides.
- **The name**: a component with a `Zoom` property of its own hides the `.Zoom` modifier on that component (CS1955), as
  `View.Theme` does without `using MartletUI.Views`.

## Risks

- **System menu bar of macOS**: whether AppKit also sends the key of a menu item to the window is not known; the
  takeover rule makes the answer irrelevant. To check by hand in the sample app on macOS, as the system bar's shortcuts
  are today.
- **Open menus and pop-ups** have a top level of their own, which the transform may not reach: whatever they do
  today, they keep doing; to check, and to document.
- **A loop of writes**: a setter that refuses the bound (it always sets 5) would loop; the host writes a bound back once
  per value it reads.

## Alternatives

| Alternative | Example | Why not |
|---|---|---|
| A static property | `MartletApp.Zoom = 1.25;` | Imperative, as `Themes.Select` (rejected): the view no longer says how it is displayed; one value for every window; to be shown, it would have to be state anyway |
| A window service | `window.Zoom += 0.1` on an injected `IWindow` | Imperative too, and a service to inject for one number |
| Keep `app.Window.Zoom` as the initial value | `app.Window.Zoom = 1.25` and `.Zoom(Bind.Zoom)` | Two ways to set the same value, and a rule to say which one wins |
| A read-only environment value | `Environment.Zoom`, read by views, set by the shortcuts | The application still cannot set it without a call |
| Any subtree now (CSS `zoom`, Compose's `LocalDensity`) | `Canvas(Draw).Zoom(2)` | A transform around each zoomed control in `Decorations` (detached and attached again when it gains one), zooms that multiply, and a rule for which zoom the shortcuts drive; possible later without breaking |
| Scale the values of the theme (SwiftUI's Dynamic Type) | Font sizes and padding multiplied in each adapter | Touches every adapter and template; the transform scales everything, sharp |
| The shortcut switch in the modifier | `.Zoom(Bind.Zoom, shortcuts: false)` | `ZoomShortcuts` exists and also applies without a modifier |

## Unresolved questions

- Ctrl + mouse wheel and the pinch of a trackpad, as browsers do: later?
- Should the bounds and the step be public (`ZoomLimits.Max`), to disable "Zoom In" at 300 % or to give a slider its
  range? Recommended: not now; clamping makes `Zoom += 0.1` at the bound harmless.
- Saving the zoom between runs stays the application's job, as for the theme (a known debt).

## Implementation results

Implemented on 2026-12-07, in one lot, as designed:

- `WindowZoom` (`Hosting/`) takes the zoom out of `MartletHost`: the transform, the bounds, the shortcuts, the scope that
  reads the binding, and the write-back. The host applies `Reconciler.RootZoom` after each update. When a bound is
  written back, the host updates again at once, so that a view that shows the zoom never shows the refused value.
- The root view is recognized by its place (that of the root, followed by the suffixes of the contents of components).
  A group at the root gives its zoom to the stack that it becomes, instead of to each child.
- `View.ZoomSetting` is internal: the tests of `ViewProps` now cover internal properties too.
- 12 new tests (zoom, lifetime of a closed window with a bound zoom, the View menu of the sample app); each guard fails
  its test when removed (checked by mutation: write-back once, in the same update, reported once, root group, menu
  takeover, release of the scope).
- The sample app, rendered headless at 125 % in Standard (light, dark) and Sable (light, night), shows the same
  layout scaled; its header row, wider than the window at that zoom, is cut at the right edge, as it already was with
  Ctrl +.
- Not verified: the system menu bar of macOS (the takeover rule is shared with the drawn bar, which is tested) and the
  zoom of open menus and pop-ups (see [Risks](#risks)).
