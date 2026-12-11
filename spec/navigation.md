# Navigation

- **Status**: Accepted
- **Date**: 2026-12-07 (proposed and accepted the same day)
- **Spike**: done (see [Spike results](#spike-results))
- **Implementation**: steps 1 to 3 of 4 done (see [Implementation results](#implementation-results))
- **Addendum**: [simple navigation](#addendum-simple-navigation), proposed and accepted on 2026-12-08
- **Revised**: the stack draws no bar, by the decision of 2026-12-11 (see [Title and bar](#title-and-bar))

## Summary

Let an application move between screens with `NavigationStack`, whose path is a `StateList` of the application, and
show modal content over the window with `.Sheet(Bind.ShowX, …)`, as SwiftUI does with `NavigationStack(path:)` and
`.sheet`. Pushing a screen is adding an item to the path; going back, by a button, a key or the mouse, removes it.

```csharp
public sealed partial class TasksScreen(TaskStore store) : Component
{
    // The screens above the list: one entry per screen pushed.
    public StateList<Todo> Path { get; } = [];

    public override View Body =>
        NavigationStack(Path,
            List(store.Todos, todo => Button(todo.Title, () => Path.Add(todo))),
            todo => TodoDetail(todo));

    private View TodoDetail(Todo todo) =>
        VStack(
            Toolbar(Button("‹ Tasks", Navigation.Back)).Title(todo.Title),
            TextField(todo.Bind.Title),
            Checkbox(todo.Bind.Done));
}
```

## Motivation

Today a screen replaces another with a state and a condition:

```csharp
[State] private partial Todo? Selected { get; set; }

public override View Body => Selected is { } todo
    ? VStack(Button("‹ Tasks", () => Selected = null), TodoDetail(todo))
    : TasksList();
```

- **Coming back rebuilds the list**: its controls were released, so its scroll position, its focus and the caret of its
  fields are lost.
- **No application answers the back keys of the platform** (Alt+←, the mouse back button).
- **A second level** needs a second state and nested conditions; a deep link needs to know them all.
- **A modal panel** is a `ZStack` with a scrim drawn by hand: it covers its parent only (not the window, not the menu
  bar), Tab leaves it, Escape does nothing, and the focus is not given back when it closes.

## Detailed design

### API

```csharp
public static class Ui
{
    // The destination draws an entry, re-evaluated as a ForEach row.
    public static NavigationStackView NavigationStack<T>(
        StateList<T> path, View root, Func<T, View> destination, Func<T, object>? key = null);

    // The destination creates the screen of an entry, once; the component lives as long as its entry.
    public static NavigationStackView NavigationStack<T>(
        StateList<T> path, View root, Func<T, Component> screen, Func<T, object>? key = null);

    // A bar of views, such as the header of a screen; the stack never draws one.
    public static ToolbarView Toolbar(params View?[] children);
    public static ToolbarView Toolbar([ViewBuilder] Action content);
}

public static class Modifiers   // and ComponentModifiers, with the same signatures
{
    public static ToolbarView Title(this ToolbarView toolbar, string title);
    public static ToolbarView Title(this ToolbarView toolbar, View title);
    public static ToolbarView Style(this ToolbarView toolbar, string styleName);
    public static ToolbarView Style(this ToolbarView toolbar, ToolbarVariant variant);
    public static ToolbarView Template(this ToolbarView toolbar, Func<ToolbarState, View> template);

    public static T Sheet<T>(this T view, Binding<bool> isPresented, Func<View> content) where T : View;
    public static T Sheet<T>(this T view, Binding<bool> isPresented, Func<Component> content) where T : View;
    public static T Sheet<T, TItem>(this T view, Binding<TItem?> item, Func<TItem, View> content) where T : View;
    public static T Sheet<T, TItem>(this T view, Binding<TItem?> item, Func<TItem, Component> content) where T : View;
}
```

- The item overloads exist for a reference type and for a nullable value type (`Binding<int?>`), as `.ScrollPosition`.
- The view record is `NavigationStackView`, by the rule of the other views.
- No Avalonia type is exposed.

### The path is state

The stack shows the root, then one screen per item of the path, the last one on top. Everything that moves is a change of
the path, which the application owns, reads and writes like any state:

```csharp
Path.Add(todo);                              // push
Path.RemoveAt(Path.Count - 1);               // back
Path.Clear();                                // back to the root
Path.Clear(); Path.AddRange([project, todo]);  // a deep link: one update, two screens
```

- **A `StateList<T>`**, not a `[State]` collection with `Bind.Path`: it is the type of a collection that changes in
  Martlet (`Path.Add(todo)` instead of `Path = [.. Path, todo]`), it notifies by itself and from any thread, and the stack
  writes it when the user goes back.
- **The path is read in a scope of its own**, as the binding of `.ScrollPosition`: pushing a screen does not re-evaluate
  the `Body` that declares the stack.
- **One destination function** draws every entry. Several kinds of screens are a hierarchy of records and a `switch`.
  C# does not know that the hierarchy is closed: the `switch` needs a discard arm (CS8509 otherwise, an error with
  warnings as errors), and a kind of screen that it forgets fails at run time. The
  [addendum](#addendum-simple-navigation) proposes a destination per type instead.

  ```csharp
  public abstract record Route
  {
      public sealed record Detail(Todo Todo) : Route;
      public sealed record Settings : Route;
  }

  NavigationStack(Path, Home(), route => route switch
  {
      Route.Detail(var todo) => TodoDetail(todo),
      Route.Settings => SettingsScreen(),
      _ => throw new UnreachableException(),
  })
  ```

- **An entry is identified like a `ForEach` row**: by the key function, the `Id` of an `IIdentifiable` item, otherwise by
  the item; two equal items (the same task pushed twice) fall back to their rank. A screen whose item is still in the
  path keeps its place when the items below it change.
- **No navigator**: there is no `Navigator.Push(…)`. A call would hide the stack in the framework, where the application
  cannot read it (which screen is shown?), test it without a window, save it, or restore it from a link; the theme
  (`Themes.Select`) and the zoom (`MartletApp.Zoom`) were rejected for the same reason. The view says what is shown,
  the state says where the user is.
- **No `NavigationLink` yet**: SwiftUI's link finds its path in the environment, which Martlet does not have before 0.4.
  A button adds to the path (`Button(todo.Title, () => Path.Add(todo))`); a component deep in the tree receives the path,
  as `TodoList` receives the `TaskStore` today. The [addendum](#addendum-simple-navigation) proposes a link now, through
  the internal environment that carries the theme.

### The state of a pushed screen

The two overloads answer the question of where the state of a screen lives, and C# picks the right one by itself: a
lambda that returns a component type converts better to `Func<T, Component>` than to `Func<T, View>` (a user-defined
conversion).

- **A destination that returns a `View`** is a `ForEach` row: a scope that is re-evaluated when what it reads changes,
  and with the scope that reads the path. It creates nothing that must survive; the state of the screen belongs to the
  item (`todo.Bind.Title`), the rule that MVU016 already teaches. Creating a component there is reported by MVU016, whose
  description gains a third remedy: return it from a function that returns `Component`.
- **A destination that returns a `Component`** creates the screen of an entry. It is called once, when the entry
  appears in the path, without tracking what it reads, and the component lives as long as its entry: covered, it keeps
  its state; popped, it is released; pushed again, it is a new screen, as in SwiftUI. MVU016 does not report it (a lambda
  that does not return a `View` already runs outside the view).

  ```csharp
  // A form with its own draft: kept while the user opens a sub-screen and comes back, gone after Save or back.
  NavigationStack(Path, Home(), todo => new TodoEditor(todo, store))
  ```

A `switch` that mixes components and views returns `View`: each arm then returns the same kind (components, or views
whose state lives in the items).

### Covered screens

A covered screen is **kept and hidden**: its scopes, nodes and controls stay, and its control is not visible (not
measured, not drawn). Coming back shows it as it was: scroll position, caret, selection, the controls of a template.

- **Lifecycle**: a covered screen disappears and an uncovered one appears again, as in SwiftUI and Compose. Its
  `.OnDisappear` actions run when it is covered, its tasks are cancelled, and its `.OnAppear` actions run and its tasks
  restart when it is on top again. A view added to a covered screen appears when the screen is uncovered.
- **Updates**: a covered screen keeps following its state, so that it is up to date when the user comes back; a scope
  that nothing changed costs a check.
- **Focus**: the stack remembers which control of a screen had the focus when it was covered, and focuses it again when
  the screen is on top (Avalonia drops the focus of a hidden control and does not give it back: see the spike).
- **Memory**: the screens of the path stay in memory until they are popped (8 to 10 MiB of managed heap for a screen of
  100 rows with a button each, released when it is popped: see the spike). A `List` keeps the rows that it realized only.

### Going back

Going back removes the last item of the path, as an action, so the views that show the path follow. It goes back in the
innermost visible stack that has an entry: a stack in a sheet before the stack behind the sheet, a stack shown in a
covered screen never.

| Input | Goes back |
|---|---|
| A button of the screen that calls `Navigation.Back()` | Yes |
| Alt+← (every desktop), the back button of a mouse | Yes: Avalonia raises `TopLevel.BackRequested` (its `PlatformHotkeyConfiguration.Back`) |
| Cmd+[ on macOS (Finder, Safari, Xcode) | Yes: added by the host, which Avalonia does not do |
| The back button of Android | Yes, through `BackRequested`, with the mobile hosts |
| Escape | No: it belongs to the field, the open menu or the sheet; no desktop application goes back with it |
| A swipe (trackpad, edge of a touch screen) | Later, with the animations of 0.4 |

A text field keeps its own keys: on macOS, Option+← moves the caret by a word and must not go back as well (see
[Risks](#risks)).

### Title and bar

A stack draws its screens and nothing else. The title, the back button and the rest of the header of a screen are views
of that screen, so their design belongs to the application. The window keeps its own title.

`Toolbar(…)` is a general bar of views, for the header of a screen or anything else: a row that fills the width, where a
`Spacer()` sends the next views to the right. `.Title("Tasks")` shows a title in its center, or `.Title(view)` any view.
The back button is a button like any other.

The look of toolbars is that of the theme, as for the other controls: `Theme.Toolbar` (`ToolbarTheme`), changed with
`theme.WithToolbar(…)`, with styles by name (`theme.WithToolbarStyle`, `.Style("selection")`) and a template
(`ToolbarState`). Each modifier of a toolbar replaces its part of that look. Unlike the bar below, such a theme imposes
nothing: it dresses the toolbars that a screen shows, and a screen shows one only if it declares it.

Step 2 first had the stack draw a bar from `.NavigationTitle`, with a look in the theme (`Theme.NavigationBar`) and a
template. It imposed a design: the bar showed on every pushed screen, no screen could refuse it, and a template changed
it for every stack at once. The title only fed the bar, so it is gone with it. A bar made for navigation only,
`NavigationBar(title, back)`, was tried next and dropped before it was merged: a fixed glyph, button, title font and
separator left little to change, and modifiers reached the outside of the bar rather than its content.

### Sheets

```csharp
[State] private partial bool ShowSettings { get; set; }
[State] private partial Todo? Editing { get; set; }

VStack(…)
    .Sheet(Bind.ShowSettings, () => SettingsSheet(Bind.ShowSettings))   // shown while true
    .Sheet(Bind.Editing, todo => new TodoEditor(todo, Bind.Editing))     // shown while not null, for that item
```

- **A `bool` or an item**, as SwiftUI's `.sheet(isPresented:)` and `.sheet(item:)`: an item passes what to edit and
  says what is shown in one state. Another item, set while the sheet is shown, replaces its content (a new component for
  a `Component` content).
- **Content**: the same rule as destinations: a `View` content is a scope; a `Component` content is created once per
  presentation, so a form starts empty each time it opens.
- **Shown over the whole window**, in a layer of the host above the content and the drawn menu bar, inside the zoom:
  a scrim from the theme, then the content in a panel from the theme (`Theme.Sheet`, `SheetTheme`: scrim, background,
  corner radius, padding, margin to the edges of the window, maximum width), centered, at the size of its content and
  never larger than the window. Content taller than the window scrolls in a `ScrollView` of its own.
- **Modal**: the scrim takes the pointer, Tab and Shift+Tab stay in the sheet, the focus goes to its first control that
  can take it, and back to the control that had it when the sheet closes.
- **Closing**: Escape writes `false` or `null` to the binding; the content closes the sheet by writing it too, through
  the binding that it receives (as the About card does today with `Bind.ShowAbout`). A click on the scrim does nothing,
  as a sheet of macOS. There is no `onDismiss`: the change of the state is the event, and `.OnDisappear` on the content
  runs when it closes.
- **Environment**: the content inherits the theme and font of the view that declares the sheet, as the content of a
  template does, not those of the root.
- **Lifecycle**: the content appears when the binding becomes `true` or an item, and disappears when it becomes `false`
  or `null`, or when the view that declares the sheet leaves the tree; the binding is not written then, so the sheet
  shows again with its view. A sheet declared in a covered screen is covered with it.
- **Several sheets**: a sheet can declare a sheet, shown above it; Escape closes the top one. A sheet can hold a
  `NavigationStack`, whose back keys apply before those of the stack behind.

### What Avalonia provides

Avalonia 12 has a navigation control, `NavigationPage` (with `ContentPage`, `TabbedPage`, `DrawerPage` and
`PageNavigationHost`, in the manner of .NET MAUI): a stack of `Page` controls, pushed and popped by asynchronous calls
(`PushAsync`, `PopAsync`, `PushModalAsync`), with a bar, a back button, slide transitions and a gesture. It is not used:

- **An imperative API that drops calls**: during a transition, a call "returns immediately without pushing the page"
  (`IsNavigating`). Measured: a path that receives two items in one action shows one screen out of two. Driving it from
  a path would need a queue and a diff over an asynchronous API: the stack would be written twice.
- **Its look is a Fluent template of 12 parts** (bar, back button, command bars, presenters of pages and of modal pages):
  our rule is our own `ControlTheme`, so it would be rewritten anyway.
- **Its pages have their own lifecycle** (`NavigatedTo`, `NavigatedFrom`), beside ours, which follows the nodes.

What is taken from Avalonia: `TopLevel.BackRequested` and the back gestures of the platform, `IsVisible` (a hidden
control is neither measured nor drawn), and `KeyboardNavigationMode.Cycle` to keep Tab in a sheet. `NavigationPage`
stays an option for the mobile hosts (safe areas, the system back button, the edge swipe), behind the same API.

### Precedents

- **SwiftUI**: `NavigationStack(path: $path) { root.navigationDestination(for: Todo.self) { … } }`, a path of values
  (`NavigationPath` for several types), `NavigationLink(value:)` that finds the path in the environment, the state of a
  pushed view kept while it is in the stack, `.onDisappear` when it is covered; `.sheet(isPresented:)`,
  `.sheet(item:)`, `@Environment(\.dismiss)`, `.interactiveDismissDisabled()`.
- **Compose Navigation**: `NavHost` and `composable<Route> { … }`, pushed by `navController.navigate(route)`: the back
  stack belongs to an imperative controller; the state of an entry lives in its `rememberSaveable` values and its view
  model, and a covered destination leaves the composition. **Navigation 3** gives the back stack to the application, a
  state list (`NavDisplay(backStack, onBack = { backStack.removeLastOrNull() }, entryProvider = …)`), which is the
  model chosen here. Sheets and dialogs are composables shown by a condition (`if (show) ModalBottomSheet(onDismissRequest
  = …) { … }`).

Martlet takes the path of values and the destination declared with the stack from SwiftUI, the back stack owned by the
application from Navigation 3, and keeps its own two-way bindings: the stack writes the path, the sheet its binding.

### Diagnostics

No new diagnostic: a path that is not a `StateList` does not compile, and MVU016 reports a component created in a
destination or a sheet content that returns a `View`, with the remedy of the `Component` overload in its description.

### Delivery order

Each step is its own change, with its tests, the sample app, `docs/navigation.md`, the README and the changelog:

1. **`NavigationStack`** (done): the path read in its own scope, both destinations, covered screens kept with their lifecycles,
   the focus given back. Tests: the spike's, plus the rows of a `List` in a covered screen, a stack in a screen, a closed
   window (`LifetimeTests`).
2. **Bar, title and back** (done, the bar [revised](#title-and-bar) since): `.NavigationTitle`, `NavigationBarTheme` and
   its template, the back button, `BackRequested`, Cmd+[ on macOS, the innermost visible stack. The sample app opens a
   task in a screen of its own.
3. **Simple navigation** ([addendum](#addendum-simple-navigation), done): a stack that keeps its path,
   destinations by type, `NavigationLink`, `Navigation.Back()`. The sample app drops its `Path`: a link on each row,
   `Navigation.Back()` in Delete; its tests check the screen shown instead of the path.
4. **Sheets**: both bindings, both contents, the host's layer, modality, Escape, the focus, `SheetTheme`. The sample
   app's settings (theme, mode, zoom) move to a sheet opened from the View menu.

## Strengths

- **Declarative**: the view declares the stack and its destinations, the path is state; no call hides where the user
  is, and a test checks `Path` without a window.
- **The common case in one line**: `NavigationStack(Path, Home(), todo => TodoDetail(todo))`, `Path.Add(todo)`,
  `.Sheet(Bind.ShowSettings, …)`.
- **Screens come back as they were left**, as on every platform: scroll, caret, focus, state.
- **The lifecycle of SwiftUI and Compose**: a covered screen disappears, so its tasks stop.
- **One rule for state**: a view's state lives in its items; a screen with its own state is a component created once per
  entry or per presentation, which C# chooses from the return type.

## Weaknesses

- **Memory grows with the depth of the stack**: every screen of the path keeps its controls until it is popped.
- **Two overloads that differ by the return type**: a `switch` that mixes components and views falls on the `View`
  overload, which MVU016 then reports.
- **The path is passed down by hand** until the environment of 0.4 (`NavigationLink`, a `Dismiss` action). The
  [addendum](#addendum-simple-navigation) removes this weakness.
- **One destination function per stack**: a module cannot register its own screens (SwiftUI's
  `.navigationDestination(for:)` declared anywhere). The addendum declares one destination per type on the stack.
- **No transitions and no swipe** before the animations of 0.4: a screen replaces the other at once.
- **No way back by default**: a screen that shows no back button is left with the keys or the mouse only.

## Risks

- **Option+← in a text field on macOS**: Avalonia's back gesture is Alt+← on every desktop, macOS included (measured on
  the platform of macOS), and Option+← moves the caret by a word there. Without a screen, the field ignored Alt+← and the
  stack went back; whether Avalonia raises `BackRequested` after a field handled the key must be checked in a real window.
  Planned rule: a back key that a focused text field handles does not go back.
- **The rule of covered lifecycles depends on places**: a kept screen is not visited, so its lifecycles are found by the
  place of their node, under the place of the screen. The rows of a `List` (roots of their own) and the content of a
  sheet in a covered screen must follow it: not covered by the spike.
- **Sheets were not built by the spike**: their content is a root of the reconciler shown in a layer of the host, as the
  rows of a list are roots shown in their containers; only Avalonia's part (scrim, Tab, focus) was measured.
- **The menu bar while a sheet is open**: the drawn bar is covered, but the host still receives its shortcuts; the
  system bar of macOS stays active, as with any sheet of macOS (see [Unresolved questions](#unresolved-questions)).
- **Windows and Linux**: the spike ran headless and on macOS only.

## Alternatives

| Alternative | Example | Why not |
|---|---|---|
| An imperative navigator | `Navigator.Push(new Detail(todo))`, `Navigator.Pop()` | The stack is hidden in the framework: not readable, testable, saved or restored by the application; rejected for the theme and the zoom for the same reason |
| Destinations declared by name (Compose Navigation 2) | `Route("detail/{id}", id => …)` and `navController.Navigate("detail/3")` | Strings to parse, a controller to call, a back stack that the application does not own; Compose itself moved away from it with Navigation 3 |
| A path of components | `StateList<Component> Path`, `Path.Add(new TodoDetail(todo))` | Views in the state: no equality, no saving, no deep link from data, and the screens are built in the actions instead of declared with the stack |
| A `[State]` collection | `[State] ImmutableList<Todo> Path` with `Bind.Path` | `Path = Path.Add(todo)` at each push; a changing collection is a `StateList` in Martlet |
| SwiftUI's destinations by type | `.NavigationDestination<Todo>(todo => …)` anywhere in the stack | A search through the tree for each entry; the [addendum](#addendum-simple-navigation) declares them on the stack instead |
| Release covered screens (Compose) | The list is rebuilt when the user comes back | Scroll, caret and focus are lost, or saved and restored one by one (`rememberSaveable`) |
| Avalonia's `NavigationPage` | Our stack drives `PushAsync` and `PopAsync` | Calls dropped during transitions, a Fluent template of 12 parts, a second lifecycle (see [What Avalonia provides](#what-avalonia-provides)) |
| A sheet in a window of its own | `Window.ShowDialog(owner)` | Not available on mobile or in the browser; a second window to theme and to place; the in-window sheet works everywhere |
| `.Sheet` with an `onDismiss` action | `.Sheet(Bind.Show, Content, onDismiss: Save)` | The binding already changes; `.OnDisappear` on the content covers it |

## Unresolved questions

- `NavigationLink(label, value)` and a `Dismiss` action for a view deep in the tree: with the environment of 0.4?
  Recommended at first: yes, not before. The [addendum](#addendum-simple-navigation) proposes them now, through the
  internal environment.
- The title of the window from the screen on top?
- Keeping the user from leaving a screen (unsaved changes): ignore the back keys, or ask first? Recommended: later.
- Release covered screens beyond a depth, or when the application asks? Recommended: not before a real application needs
  it.
- Sheets: closed by a click on the scrim (`.SheetDismissOnScrim()`)? Placed at the top of the window, as macOS attaches
  them to the title bar, or centered (proposed)? The shortcuts of the drawn menu bar while a sheet is open: run (as the
  system bar of macOS) or blocked? Recommended: blocked, except the zoom.
- Saving the path between runs is the application's job, as for the theme: the items are its data.
- `NavigationSplitView` (a sidebar and a detail) and `TabView`: their own specifications.
- Should the screen created once per entry become the components created in the view of the roadmap (`CounterCard();`
  without a field)? The mechanism is the same: a scope built once, without tracking.

## Addendum: simple navigation

- **Status**: Accepted (2026-12-08, proposed and accepted the same day)
- **Spike**: done on 2026-12-08 (see [Spike results of the addendum](#spike-results-of-the-addendum))

Steps 1 and 2, used in the sample app, show three frictions:

- **The path is passed by hand.** The root declares `Path` and gives it to every component that pushes a screen or
  goes back: `TodoList` for its "›" buttons, `TaskScreen` for Delete. These components receive a state that they do not
  need otherwise.
- **Several kinds of screens need a hierarchy and a `switch`.** C# does not know that a hierarchy of records is closed:
  the `switch` needs a discard arm, and a kind of screen that it forgets fails at run time anyway. The hierarchy only
  adds a type per screen.
- **Going back from a screen** needs the path too (`path.Remove(todo)`).

SwiftUI answers all three with its environment: a stack without a path, `NavigationLink(value:)`,
`.navigationDestination(for:)` per type, and `dismiss`. Martlet has no public environment before 0.4, but it has an
internal one, `ViewEnvironment`: it carries the theme down every branch and is kept on each node and each scope, so a
scope computed again alone finds it. The addendum adds the nearest stack to it, without waiting for 0.4.

### API of the addendum

```csharp
public static class Ui
{
    // The stack keeps its path: nothing to declare.
    public static NavigationStackView NavigationStack(View root);

    // The application keeps the path; its items are drawn by the destinations of their type.
    public static NavigationStackView NavigationStack<T>(StateList<T> path, View root);

    // A button that pushes a value on the nearest stack.
    public static ButtonView NavigationLink(string label, object value);
}

public static class Modifiers   // and ComponentModifiers for .NavigationLink
{
    // The screen of the entries of type T: a view computed again with its entry, or a component created once per entry.
    public static NavigationStackView Destination<T>(
        this NavigationStackView stack, Func<T, View> destination, Func<T, object>? key = null);
    public static NavigationStackView Destination<T>(
        this NavigationStackView stack, Func<T, Component> screen, Func<T, object>? key = null);

    // Any view pushes a value when it is tapped, as .OnTap runs an action.
    public static T NavigationLink<T>(this T view, object value) where T : View;
}

public static class Navigation
{
    // The stack of the screen whose action is running, kept across an await.
    public static NavigationHandle Current { get; }

    public static void Push(object value);   // Current.Push(value)
    public static void Back();               // Current.Back()
    public static void BackToRoot();         // Current.BackToRoot()
}
```

The sample app after the addendum:

```csharp
// TodoApp: no Path.
NavigationStack(ScrollView(Cards()))
    .Destination<Todo>(todo => new TaskScreen(todo, _tasks))

// TodoList: the "›" of a row.
NavigationLink("›", todo).Style(ButtonStyle.Ghost)

// TaskScreen: Delete goes back, then removes the task.
Button("Delete", () => { Navigation.Back(); store.Remove(todo); }).Style(ButtonStyle.Danger)
```

Several kinds of screens need no hierarchy, one destination per type:

```csharp
NavigationStack(Home())
    .Destination<Todo>(todo => new TaskScreen(todo, store))
    .Destination<Project>(project => new ProjectScreen(project, store))
    .Destination<SettingsPage>(_ => new SettingsScreen(settings))
```

### Rules of the addendum

- **Which stack**: the nearest stack above the link, or above the control whose action runs, found in the environment
  of its node. An action with no stack above it (the menu bar, a shortcut of the window) acts on the stack that the back
  keys use: the innermost visible stack, or the one that holds the focus of two side by side. Without any stack,
  `Navigation.Current` throws `InvalidOperationException`, reported as the error of the action.
- **Which destination**: the destination of the type of the entry, else of its nearest base type
  (`.Destination<Route>` draws every `Route`). An entry without a destination shows an error in place of its screen and
  reports it, as a view that throws does.
- **The path of a stack that keeps it** is a `StateList<object>` created with the node of the stack and released with
  it: kept across updates and hot reload, new for a stack that a condition removes and shows again. The application
  cannot read it. An application that needs to (a deep link, a test, saving where the user is) gives its own path,
  which `NavigationLink` and `Navigation` then write.
- **Identity**: unchanged, by the key of the destination, the `Id` of an `IIdentifiable` item, otherwise the item.
- **Across an `await`**: an async action keeps its `Navigation.Current`, as it keeps its cancellation token, so
  `await store.SaveAsync(); Navigation.Back();` works. The handle does not hold a closed window.
- **The forms of steps 1 and 2 stay**: `NavigationStack(path, root, destination)` is
  `NavigationStack(path, root).Destination(destination)` in one call. Nothing is removed, and no code has to change.

### What the addendum changes in the accepted design

- **"One destination function draws every entry"** becomes one destination per type, declared on the stack. Not
  anywhere in the stack as in SwiftUI: there is one place to look, and no search through the tree.
- **"No `NavigationLink` yet"** becomes `NavigationLink` and `Navigation` now, through the internal environment. The
  public environment of 0.4 will expose the same mechanism to applications.
- **"No navigator"** still holds: `Navigation` does not hide a stack in the framework, it writes the path of the stack.
  When the application gives its path, where the user is stays readable, testable and saved. A stack that keeps its
  path trades this for simplicity, by the choice of the application.

### Risks of the addendum

Raised by a spike outside the repository, before the code (see [its results](#spike-results-of-the-addendum)):

1. **The environment reaches every place**: a link in the `Body` of a component computed again alone, in a row of a
   `List` (a root of its own), in a template (the bar), and in a screen of a nested stack.
2. **Every action knows its node**: the places that call `Reconciler.Run` (buttons, taps, check boxes, the submit of a
   field, menu items, shortcuts), and the fallback of those that have no node.
3. **The context across an `await`** without holding a closed window: today the context of an action is taken before
   the first `await` only.
4. **The path kept by the node**: kept across updates and hot reload, released with the node, with covered screens and
   their lifecycles unchanged.
5. **Destinations by type**: the lookup by base type, cached per type, and MVU016 for a `Destination<T>` returning a
   view that creates a component.

### Alternatives of the addendum

| Alternative | Why not |
|---|---|
| Wait for the public environment of 0.4 | Until then, every application with screens passes its path by hand, as the sample does |
| A navigator given to the destinations, `(todo, nav) => …` | Still passed by hand to the components below the screen |
| A path of components, `Path.Add(new TaskScreen(todo))` | Rejected by the accepted design: no equality, no saving, screens built in actions |
| SwiftUI's destinations anywhere in the stack | A search through the tree for each entry, and destinations that come and go with conditions |
| A hierarchy of records and a `switch` (today) | A type per screen and a discard arm, and the compiler does not check that every kind is drawn |

### Questions of the addendum

Resolved on 2026-12-08, with step 3, as proposed:

- **`Navigation.Back()`**, not `Dismiss()`: a sheet closes by its binding, so "back" says what it does.
- **The forms of steps 1 and 2 stay**, documented second, for an application that owns its path.
- **A link that pushes on an outer stack**, from a screen of a nested stack: later, as in SwiftUI.
- **Delivered before the sheets**, as step 3.
- **Two destinations of the same type**: the later one replaces the earlier one, as a later modifier does.
- **An action that resumes after its window closed** is stopped by `Navigation` as by its token: `Navigation.Current`
  throws `OperationCanceledException` with the token of the action, which an async action takes as its cancellation,
  without an error. The spike reported an `InvalidOperationException` for a menu item, and nothing for a button.

### Spike results of the addendum

Done on 2026-12-08 on a copy of the repository, with the same versions as the [first spike](#spike-results):
`NavigationHandle` and `Navigation`, the path of a stack kept by its node, both overloads of `.Destination<T>`,
`NavigationLink` and `.NavigationLink(value)`, the handle of the nearest stack in `ViewEnvironment`, the node given with
each action, the context of an action in an `AsyncLocal`, and the stack that the host finds for an action without one.
The forms of steps 1 and 2 became `NavigationStack(path, root).Destination(destination, key)`: the 483 tests of the
repository pass, unchanged but for two internal tests that build the reconciler. The sample app moved to the addendum
(no `Path`, `NavigationLink("›", todo)` on each row, `Navigation.Back()` in Delete): it builds without a warning, and
its tests pass, checking the screen shown instead of the path. 25 headless tests (two measure, one looks for what keeps
a path) and one generator test probe the risks.

| Risk | Check | Result |
|---|---|---|
| 1 | A link in a component computed again alone (its state changed, the root not computed) | Pushes on its stack |
| 1 | A link in a row of a `List` | Pushes on its stack: a row takes the environment of its list |
| 1 | The bar and every node of the screens | Have the handle of their stack; the node of the stack keeps the environment above it |
| 1 | Links of two nested stacks | Each pushes on the nearest stack, which alone has the destination of its value |
| 2 | A tap (`.NavigationLink(value)`), a check box, the submit of a field, the task of a screen | Each finds its stack through its node |
| 2 | A shortcut of the menu bar, above one stack | `Navigation.BackToRoot()` acts on the innermost visible stack |
| 2 | The same, two stacks side by side | Acts on the stack that holds the focus |
| 2 | An action without any stack | `InvalidOperationException`, reported as the error of the action |
| 3 | `await Task.Yield(); await Task.Delay(20); Navigation.Back();` | Goes back |
| 3 | The `.Task` of a screen goes back after an await; the task of an outer screen pushes while an inner stack is visible | Both act on their own stack |
| 3 | The window closed while an action awaits (a button, a menu shortcut) | Window and host collected. When it resumes, the button goes back on a path that nothing shows, without error; the menu action finds no stack (`InvalidOperationException`, reported), its token cancelled |
| 3 | What an action posts itself (`Dispatcher.UIThread.Post`) | Keeps the context, as an await does |
| 3 | The update posted by a state change after an await | Ran in the context of the action, until the host posted it with `ExecutionContext.SuppressFlow()`: a `Body` then runs outside any action |
| 4 | A draft typed in a screen (a component), then an update of the parent, then a hot reload | Same screen, same draft; the component created once |
| 4 | A stack removed by a condition, then shown again | Its path is collected while the window stays open; the stack starts from its root |
| 4 | The root screen covered, then uncovered | `appear, disappear, appear` |
| 5 | Destinations of `Route`, of `ProjectRouteBase` (abstract, below `Route`) and of `IPage` | The exact type, else the nearest base type (`DeepRoute` → `ProjectRouteBase`), else the interface |
| 5 | An `int` pushed without a destination | The error in place of the screen ("add '.Destination<Int32>(…)'"), reported once; the back button works |
| 5 | `NavigationLink("Open", 42)` on a `StateList<TodoRoute>` | `ArgumentException`, reported; the path unchanged |
| 5 | MVU016 | Reported for `.Destination<int>(id => VStack(new Editor(id)))`, not for `id => new Editor(id)`, with the analyzer unchanged |
| 5 | Cost (Release, headless) | A lookup: 166–203 ns for a type five levels deep among 10 destinations, 264–291 ns for an interface. With 20 screens, a push or an update of the parent looks up 20 types (6 µs at most): no cache needed |
| — | Cost of the mechanism (20 screens of 100 rows with a text and a button) | An update of the parent: 30–43 ms before, 26–42 ms with the spike; a push then a pop: 71–103 ms before, 72–79 ms with the spike. The same within the noise |

Mutations, each caught by the tests:

| Mutation | Tests that fail |
|---|---|
| The screens without the handle of their stack | 3: the bar, nested links, the closed window |
| A button run without its node | 2: nested links, the closed window |
| The bar built in the environment of the stack's node | 1 |
| The context of an action thread-static, as before | 4: every await |
| The update posted with the context of the action | 1 |
| The host held strongly by the search for a stack | 2, one of them in `LifetimeTests` |
| A new path at each update of a stack that keeps it | 18, three of them in `TodoDemoTests` |
| The destination of the exact type only | 1 |
| The task of a screen run without its node | 1, a probe added when this mutation first survived |
| The entries of the stack rebuilt at each visit | 3 existing tests (`NavigationStackTests`, `TodoDemoTests`) |

Lessons from the spike:

- A link reads nothing when it is built: `NavigationLink(label, value)` is
  `Button(label, () => Navigation.Push(value))`. It finds its stack when it runs, through the node of its control.
  The environment already reaches rows and templates; only the bar had to be built in the environment of the screens.
- The search for a stack hides a missing environment: with one stack on screen, every test passes without the handle.
  The tests of step 3 need nested stacks, and two side by side, to see where an action goes.
- The context must flow with the execution context (`AsyncLocal`), and the host must post its updates without it
  (`ExecutionContext.SuppressFlow()`); otherwise an update after an await runs inside the action.
- The search for a stack runs when the action asks for it, and holds the host by a weak reference: held strongly, it
  keeps a closed window.
- The entries of a stack are built once per view of the stack and per path, and kept on the node: rebuilt at each
  visit, they compute the screens again for an update beside the stack.
- In a Debug build, a test that clicks a control in its own body keeps that control alive until it returns, and with it
  the node and the path: the probes of memory click in a method of their own.
- Not a risk of the addendum, but measured by it: an update of the view that declares the stack computes every screen
  drawn by a view again (1,921 scopes for 20 screens of 100 rows), before as with the spike, since the screens are rows
  of `ForEach`. A covered screen drawn by a view could wait until it is uncovered: to decide later.

## Spike results

Done on 2026-12-07 on a copy of the repository (Avalonia 12.2.1, .NET SDK 11 preview 7, tests on .NET 10): a
`NavigationStackView` and its adapter (the pages in a `Panel`, all but the last hidden), both overloads of
`NavigationStack`, a scope built once (`ScopeView.Remember`), the rule of covered lifecycles in `LifecycleTracker`, and
`BackRequested` in `MartletHost`; 10 headless tests. The 427 tests of the repository still pass. Unlike the design, the
spike read the path in the `Body` that declares the stack, and drew no bar.

| Check | Result |
|---|---|
| Push, push, pop | The top screen is shown, the others are hidden and stay in the tree |
| Lifecycle of covered screens | `appear home, disappear home, appear 1, disappear 1, appear home` |
| Task of a covered screen | Cancelled when covered, started again when uncovered, cancelled when popped |
| Controls of a covered screen | The same `ScrollViewer`, still at 800 px, and the same button when the user comes back; the covered screen followed its state meanwhile |
| Focus | Lost when the screen is hidden, not given back by Avalonia when it shows again: the stack must do it |
| A screen created once per entry | C# chose the `Component` overload for a lambda that returns `new Editor(…)`; the draft typed in it survives two updates of the parent and a covering screen; two entries, two components; popped then pushed again, a new one |
| Mutations | Without the rule of covered lifecycles, two tests fail; without the scope built once, the test of the draft fails |
| `BackRequested` | Raised by Alt+← and the back button of the mouse; not by Escape, Cmd+←, Cmd+[ or the BrowserBack key. On the platform of macOS (not headless), `PlatformHotkeyConfiguration.Back` is Alt+← only |
| Alt+← in a focused field (headless) | The stack went back; the caret did not move |
| Cost (Release, headless; screens of 100 rows with a text and a button) | An update of the parent: 0.10–0.14 ms with 1 or 5 screens, 0.33–0.41 ms with 20 (the screens are kept, not re-evaluated); a pop with 19 screens below: 11.5–12.7 ms; back to the root from 20 screens: 67–76 ms |
| Memory (same screens) | 13.8 MiB of managed heap with 1 screen, 45.5 with 5, 190 with 20; 8.9 MiB after going back to the root |
| Avalonia's `NavigationPage`, default transition | Two pushes in one action: one page pushed, the second call dropped (`IsNavigating`); headless, the transition never ended, so the later calls were dropped too |
| `NavigationPage` without transition | Three pages; the covered page detached from the visual tree, its scroll offset kept; `BackRequested` on the window not handled (it needs `PageNavigationHost`) |
| A sheet layer in plain Avalonia (scrim, `KeyboardNavigationMode.Cycle`) | A click on the scrim reaches nothing behind; Tab ×7 stays in the sheet, Shift+Tab from its first control goes to its last; after it closes, nothing has the focus |

Lessons from the spike:

- A kept screen is not visited, so its lifecycles cannot be marked during the update: they are found by the place of
  their node under the place of a covered page. The spike kept the covered places of each stack in a dictionary keyed by
  the place of the stack; the implementation must release them with the stack's node.
- A scope built once calls its function outside `Scope.Evaluate`, so it subscribes to nothing; it must also ignore the
  re-evaluation of every scope after a hot reload, or the screen would be created again (the component's own scope is
  re-evaluated instead).
- `ScopeView.ModifierWrapper` compares a scope with a plain copy of it: a new property of `ScopeView` must be copied
  there, otherwise every entry is wrapped as if it had modifiers.

## Implementation results

### Step 1: `NavigationStack` (2026-12-07)

As designed, with these choices of implementation:

- **The path is read in a scope of its own**, below the place of the stack (`NavigationStackView.Entries`): the root and
  the screens are reconciled in it, each at its place among the children of the stack, so pushing re-evaluates that
  scope and not the `Body` that declares the stack.
- **A screen that is a component** is the content of a scope built once (`ScopeView.BuildsOnce`): its function runs in
  `Scope.Evaluate`, which clears the scope's dirty flag, inside `Scope.Untracked`, which records no state. Built outside
  `Scope.Evaluate`, as in the spike, the scope would stay dirty, and the scopes around it would never be kept as they
  are. Hot reload re-evaluates every scope but those.
- **Each screen is in a container of its own** (`ScreenHost`), which the stack hides; the control of the view is never
  hidden, because a view whose decorations change gets another root control, which would then show below the screen on
  top. The container remembers the focused control before it is hidden, and focuses it again, after the update, when it
  is on top.
- **The covered screens** (`CoveredScreens`) are recorded under the scope that reads the path, and forgotten when that
  scope leaves the tree; `LifecycleTracker` asks it whether a node is below a covered place (`ChildSlots.Contains`).
- **`OnDisappear` runs once per `OnAppear`**: a covered screen that the window then closes, or that leaves the path,
  does not disappear twice.

Tests: 18 in `NavigationStackTests` (the spike's, a view destination following its item, a view added to a covered
screen, the rows of a `List` in a covered screen, a stack in a screen, a stack that leaves the tree, a screen removed
below the top, a state read while a screen is created, the number of scopes checked beside the stack, hot reload,
closing the window), one in `LifetimeTests` (a closed window with covered screens is released) and two for MVU016 in
`GeneratorTests`. Each of these mutations fails at least one test: no covered rule, `OnDisappear` run twice, the build
of a screen tracked, hot reload marking the screens built once, a stack not forgotten, the focus not given back, a
screen re-evaluated, the path read by the declaring `Body`, every screen visible. The 455 tests of the repository pass on .NET 10 and .NET 11.

### Step 2: bar, title and back (2026-12-08)

The bar, the title and their theme, described here as they were built, were removed on 2026-12-11 (see
[Revision](#revision-no-bar-drawn-by-the-stack-2026-12-11)); going back works as described.

As designed, with these choices of implementation and these findings:

- **The bar is the template of the stack**: a view (the standard bar, or `Theme.NavigationBar.Template`) reconciled
  below the place of the stack, as the template of a control, so it takes the theme of the stack like any view, and the
  bar of a stack in a covered screen is covered with it. The titles are read from the root views of the screens once they
  are reconciled (an internal `View.ScreenTitle`), so the title follows the state it reads, and so does the label of the
  back button, which comes from a covered screen. A group returned as a screen keeps its title when it is shown as a
  stack.
- **`NavigationBarTheme`** has two properties more than planned: `Spacing` (between the back button and the title) and
  `BackGlyph` (`‹`, before the label of the back button). The bar shows above the screen on top and takes its natural
  height; the screens fill the rest of the stack.
- **`TopLevel.BackRequested` is not used.** Measured (headless): Avalonia raises it while it pre-processes the input,
  before the key goes down the tree, and without saying whether a key or the mouse raised it; handled, the key never
  reaches the focused control. Going back there would take Option+← from the text fields of macOS. The host reads the
  inputs itself:
  - the back keys (`PlatformHotkeyConfiguration.Back`, Alt+← on every desktop, and Cmd+[ on macOS) **on their way
    down**, because the window takes the arrows otherwise: with nothing focused, the XY focus navigation of Avalonia
    moved the focus to a button on Alt+←, and the drawn menu bar took Alt+← to move into its menus;
  - when a text field has the focus, **after the field**, so a key that the field uses stays with it (headless, the
    field moves its caret on Alt+←), and Cmd+[ still goes back;
  - the back button of the mouse (`XButton1`) on its way down, over any control.
- **The stack that goes back** is the innermost visible stack that can go back; of two side by side, the one that holds
  the focus. A stack in a covered screen is hidden, so it never goes back.
- **A menu item that declares a back key keeps it.** Measured: the drawn menu bar of Avalonia keeps Alt+← to move
  between its menus, so such an item runs from the system menu bar of macOS only.
- **Releasing Alt after Alt+← opened the drawn menu bar.** Found headless once the step was done: Avalonia calls the
  tunnel handlers of an element in the reverse order of their registration, so the back key, taken on its way down at
  the window, never reached the access keys of Avalonia, which took the release of Alt for a lone Alt. A plain Avalonia
  window does the same with any handler of the window that takes an Alt key. The drawn bar (`MartletMenuBar`) now stays
  closed while Alt is held after another key, until Alt is released or pressed again.
- **The sample app** opens a task in a screen of its own (`TaskScreen`, a component created once per entry) from a "›"
  button on each row: its title, as typed, is the title of the bar and of the row below; Delete removes the task and
  goes back.

Tests: 23 in `NavigationBarTests` (no bar without a title, the title and the back label, both following their state,
a component named by its modifier or by its `Body`, the layout, the label and height from the theme, a template, a
back action at the root, Alt+←, a field that keeps it, Cmd+[ from a field, the back button of the mouse, the innermost
stack, a covered stack, two stacks side by side, the drawn menu bar, Alt released after going back, a menu item that
declares the key), 3 in `MenuTests` (Alt alone and an access key, Alt released after a key that the window took, a
release of Alt that the window missed) and 2 in `TodoDemoTests`. Each of these 21 mutations fails at least one test:
the bar always shown, the label of the theme ignored, the back label taken from the top screen, a stack at its root
that can go back, a hidden stack that goes back, the outermost stack first, the focus ignored, a focused field that
does not keep the back keys, a menu item that does not keep them, no back key after a field, no back button of the
mouse, no back key on the way down, the screens under the bar, the title not copied by `CopyFrom`, the title of a group
lost, a back action that fails at the root; and in the menu bar, no guard against the opening, no reset when Alt goes
down, no reset when Alt is released, the release seen before the access keys, the keys that a handler took unseen.

The mutations of step 1 were run again: the first runs restored each file with an older date than its build, so an
incremental build could keep the previous mutation. On clean builds, each mutation of both steps fails its tests, and
the unchanged code passes before and after them. The 483 tests of the repository pass on .NET 10 and .NET 11.

Not checked in a real window: Option+← in a field on macOS, and Alt+← below the drawn menu bar on Windows and Linux,
with the release of Alt after it.

### Step 3: simple navigation (2026-12-08)

As in the addendum, with the answers above and these choices of implementation:

- **A stack keeps its path on its node** (`NavigationStackState`): a `StateList<object>` when the application passes
  none, the stack's `NavigationHandle`, its back action and the scope that reads the path. The handle is the same for
  the life of the node; it points to the application's path when one is passed. A stack that leaves the tree forgets
  its path, and starts again at its root when it is shown again. The scope of the entries is built again only for a
  new view of the stack or another path, as in step 1.
- **An action finds its stack through its control.** Each stack puts its handle in the environment of its screens and of
  its bar, and a control that runs an action (a button, a tap, a check box, a text field as it changes and on submit, a
  menu item, `OnAppear`, `.Task`, `OnDisappear`) passes its node to `Reconciler.Run`, which gives the host the handle
  of the node's environment. The bar is built in the environment of the screens, so a template of the theme that uses
  `Navigation` acts on its own stack.
- **An action with no stack above it** (a menu item or a shortcut declared outside the stack) finds the innermost
  visible stack when it asks for it, whether or not that stack can go back; of two side by side, the one that holds
  the focus. The search holds the host by a weak reference: a waiting action keeps its context, and the context would
  otherwise keep a closed window.
- **The context of an action is an `AsyncLocal`** (`RunningAction`), so that `Navigation` works after an `await`. The
  dispatcher of Avalonia carries the execution context into what it posts, so the host posts its updates under
  `ExecutionContext.SuppressFlow()`: otherwise an update requested after an `await` computes the views inside the
  action, where `Navigation` in a `Body` acts instead of failing.
- **The destinations** are a list on the view of the stack. An entry is drawn by the destination of its type, else of
  its nearest base class, else of the first interface it implements, in the order of declaration. An entry that no
  destination draws makes its row fail, which shows the error in place of its screen. A typed path (`StateList<T>`)
  rejects a value of another type with an `ArgumentException`.
- **The forms of steps 1 and 2** (`NavigationStack(path, root, destination)`) are `NavigationStack(path, root)` with
  `.Destination(destination)`. MVU016 reports a `.Destination` that wraps a component in a view, unchanged.
- **The sample app** keeps no path: each row has `NavigationLink("›", todo)`, and Delete in `TaskScreen` calls
  `Navigation.Back()`.

Tests: 23 in `SimpleNavigationTests` (a link and the screen going back by itself, a link in a component computed alone
and in a row of a `List`, nested stacks, a tap, a check box and a field beside an inner stack, the bar of a stack, a
menu item outside any stack on the innermost stack and on the focused one, no stack, `Navigation` in a `Body`, going
back after an `await`, the task of a screen going back and pushing, a view computed after an `await`, the path across
updates and hot reload, a stack shown again, the lookup by type, base type and interface, a later destination, an entry
without a destination, the application's path, a typed path, `Back` at the root and `BackToRoot`, a null value), 2 in
`LifetimeTests` (a closed window while an action that navigates waits, from a button and from a menu item, which then
stops without an error; a stack removed by a condition releases its path), one for MVU016 in `GeneratorTests`, and the
`TodoDemoTests` moved to the back button. Each of these 18 mutations fails at least one test: the screens without the
handle, the updates posted with the context, the path not kept by the node, a button, a tap, a check box, a submit or
the task of a screen without its node, the bar in the environment of the stack's node, a thread-static context, the
host held strongly, the entries built again at each update, the exact type only, no interface, a destination added
beside the earlier one, no check of the cancellation, a nearest stack that must be able to go back, an entry without a
destination skipped. The unchanged code passes after them. The 509 tests of the repository pass on .NET 10 and .NET 11.

Not checked in a real window: a menu item of the system menu bar of macOS acting on the stack that holds the focus.

### Revision: no bar drawn by the stack (2026-12-11)

The design of a screen belongs to the application (see [Title and bar](#title-and-bar)):

- **Removed**: `.NavigationTitle` (and the internal `View.ScreenTitle`), `Theme.NavigationBar`,
  `Theme.WithNavigationBar`, `NavigationBarTheme`, `NavigationBarState`, and the bar of `MartletNavigationStack`, whose
  layout is again that of a panel. They were public in 0.2.0-preview.5 only.
- **Added**: `Toolbar(…)` (`ToolbarView`), a row of views displayed by a `FlexStack`, as `HStack`. Its title takes the
  place of the first `Spacer()`, else the end of the row, where it grows: it is cut short when space runs out. A layout
  property (`Flex.Centered`) then centers it in the row, as near as its neighbors allow.
- **Added**: `ToolbarTheme`, `ToolbarVariant` and `ToolbarState`. A toolbar is displayed by a `Surface` around the row
  of its views, or around the view of its template. Its border has a thickness for each side (a `Thickness`, where those
  of the other controls are a number), so that a theme can draw a line below every bar, which `.Border` cannot.
- **Unchanged**: the back keys, the back button of the mouse, and the stack that they act on.
- **The sample app** shows a `Toolbar` on the screen of a task: back, its title, Delete. Its themes draw a line below
  toolbars.

Tests: the 11 for the back keys and the mouse moved to `BackNavigationTests`; the 12 of `NavigationBarTests` and the one
of `SimpleNavigationTests` for the bar of the stack are gone. New: 15 in `ToolbarTests` (the width, the spacer, the
title centered, beside a wide view, cut short, without a spacer, beside a view that grows, as any view, appearing
without replacing the controls, a block, every modifier of the look, the spacing and the alignment, the spacing of the
theme, the height, a null title), 12 in `ToolbarThemeTests` (the look of the theme, the modifiers over it, a style by
name, colors of its own, an unknown style, several styles, the theme of a branch, the template of the theme, its title
and views placed apart, the template of a toolbar over it, a template that goes, a click), one in `NavigationStackTests`
(a stack draws its screens only) and one in `SimpleNavigationTests` (the back buttons of nested screens). Each of 37
mutations of the toolbar, of its theme and of its title fails at least one test. The 525 tests of the repository pass on
.NET 10 and .NET 11.

Not checked in a real window; the toolbar and the screen of a task were looked at in a headless rendering.
