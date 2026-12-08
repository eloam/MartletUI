# Navigation

`NavigationStack` shows a root screen, then one screen per value pushed on it, as `NavigationStack` in SwiftUI and the
back stack of Compose: the last screen is on top, the others wait below it. A link pushes a value, the destination of
its type draws its screen, and `Navigation.Back()` goes back.

```csharp
public sealed class TodoApp(TaskStore store) : Component
{
    public override View Body =>
        NavigationStack(List(store.Todos, todo => NavigationLink(todo.Title, todo)))
            .Destination<Todo>(todo => new TodoScreen(todo, store));
}

public sealed class TodoScreen(Todo todo, TaskStore store) : Component
{
    public override View Body => VStack(
            TextField(todo.Bind.Title),
            Checkbox(todo.Bind.Done, "Done"),
            Button("Delete", () =>
            {
                Navigation.Back();
                store.Remove(todo);
            }))
        .NavigationTitle(todo.Title);
}
```

- **No path is passed by hand.** A link, or an action of any control below the stack, pushes and goes back on the
  nearest stack above it: the list and the screen above receive only what they show.
- **One destination per type.** `.Destination<Todo>(…)` draws every `Todo` pushed; another type of screen is another
  destination. Not anywhere in the stack, as in SwiftUI: on the stack, where they are all in one place.
- **The stack keeps its path.** The path is created with the stack and released with it: it survives the updates of
  the view that declares the stack and a hot reload, and a stack that a condition removes and shows again starts from
  its root. An application that needs to read where the user is gives its own path
  ([A path of the application](#a-path-of-the-application)).
- **An entry is identified like a `ForEach` row**: by the key function of its destination
  (`.Destination<Todo>(…, todo => todo.Id)`), the `Id` of an `IIdentifiable` item, otherwise by the item. A screen
  whose item is still in the path keeps its place when the items below it change; two equal items fall back to their
  rank.
- **The path is read on its own.** Pushing and going back compute the screens that change, not the view that declares
  the stack.
- **The stack fills the space it is given**, and each screen fills the stack, as the root view fills the window.

## Links and `Navigation`

`NavigationLink(label, value)` is a button that pushes its value; `.NavigationLink(value)` makes any view push it when
it is clicked, with the hover and pressed overlays of `.OnTap`:

```csharp
List(store.Todos, todo => HStack(Text(todo.Title).Grow(), Text("›")).NavigationLink(todo))
```

An action pushes and goes back with `Navigation`: `Navigation.Push(value)`, `Navigation.Back()` (nothing at the root),
`Navigation.BackToRoot()`. `Navigation.Current` gives the handle of the stack, which an action may keep.

- **The stack is the nearest one above the control** whose action runs, found when it runs: a link in a row of a
  `List`, in a component or in the bar pushes on the stack that shows it, and a link in a stack nested in a screen
  pushes on the nested stack.
- **An action declared outside any stack** (a menu item, a shortcut of the window) acts on the innermost visible
  stack, or on the one that holds the focus of two side by side.
- **An async action keeps its stack** across an `await`, as it keeps its cancellation token:
  `await store.SaveAsync(); Navigation.Back();` goes back on the stack of the button. If the window closed meanwhile,
  `Navigation` stops the action as its token does, without an error.
- **Outside an action**, while a view is computed, `Navigation` throws `InvalidOperationException`: a view shows the
  path, an action changes it. An action in a window without any stack reports the same exception.

## Several kinds of screens

Each kind of screen is a type with its own destination; nothing else to declare:

```csharp
NavigationStack(Home())
    .Destination<Todo>(todo => new TodoScreen(todo, store))
    .Destination<Project>(project => new ProjectScreen(project, store))
    .Destination<SettingsPage>(_ => new SettingsScreen(settings))
```

- **An entry is drawn by the destination of its type**, else of its nearest base class, else of an interface that it
  implements: `.Destination<Route>(…)` draws every `Route` that has no destination of its own.
- **One destination per type**: a later `.Destination` of the same type replaces the earlier one.
- **An entry that no destination draws** shows an error in place of its screen (in Debug), and the error is reported,
  as for a view that throws: `No destination draws the entries of type 'Project'…`. The back button still works.

## A path of the application

An application that reads where the user is (a deep link, a test, saving and restoring the screens) gives the stack its
path, a `StateList` that it owns. Links and `Navigation` write it, and so can the application:

```csharp
public StateList<Todo> Path { get; } = [];

public override View Body =>
    NavigationStack(Path, List(store.Todos, todo => NavigationLink(todo.Title, todo)))
        .Destination<Todo>(todo => new TodoScreen(todo, store));
```

- **The path says where the user is**: `Path.Add(todo)` pushes, `Path.RemoveAt(Path.Count - 1)` goes back,
  `Path.Clear()` goes back to the root. The application reads it, tests it without a window, saves it and restores it.
- **A value of another type is refused**: pushing a `Project` on a `StateList<Todo>` reports an `ArgumentException`
  and leaves the path unchanged. A path of several kinds is a `StateList` of their base type.
- **One destination in one call**: `NavigationStack(Path, root, destination)` is
  `NavigationStack(Path, root).Destination(destination)`.

## The state of a screen

The destination decides where the state of its screens lives, and C# picks the right overload by itself.

- **A destination that returns a view** draws a screen as `ForEach` draws a row: it is computed again when what it reads
  changes. Its state belongs to the item (`todo.Bind.Title`), and a component created there loses its state on every
  update (MVU016).
- **A destination that returns a component** creates the screen of an entry, once, when the entry is pushed, without
  following the state it reads. The component lives as long as its entry: covered, it keeps its state; removed from the
  path, it is released; pushed again, it is a new screen.

  ```csharp
  // A form with its own draft: kept while the user opens another screen and comes back, gone after Save or back.
  NavigationStack(Home()).Destination<Todo>(todo => new TodoEditor(todo, store))
  ```

## Covered screens

A covered screen is **kept and hidden**: its scopes and controls stay, and it is neither measured nor drawn. Coming back
shows it as it was: scroll position, caret, selection.

- **It disappears**, as in SwiftUI and Compose: its `.OnDisappear` actions run when it is covered and its tasks are
  cancelled; its `.OnAppear` actions run and its tasks start again when it is on top again. A view added to a covered
  screen appears when the screen is uncovered, and the rows of a `List` in it follow the screen.
- **It follows its state**, so it is up to date when the user comes back; a screen that nothing changed costs a check.
- **The focus comes back**: the control that had the focus when the screen was covered gets it again when the screen
  is on top.
- **It stays in memory** until its entry leaves the path: about 8 to 10 MiB of managed memory for a screen of 100 rows
  with a button each. A `List` keeps only the rows it built.

A stack can show another stack in one of its screens: the inner stack shows its screens while the screen that holds it
is on top.

## Title and bar

`.NavigationTitle("Details")` names a screen. The stack draws a bar above the screen on top when that screen has a title
or when the stack can go back: a back button labeled with the title of the screen below, then the title.

```csharp
NavigationStack(List(store.Todos, todo => NavigationLink(todo.Title, todo)).NavigationTitle("Tasks"))
    .Destination<Todo>(todo => VStack(TextField(todo.Bind.Title), Checkbox(todo.Bind.Done, "Done"))
        .NavigationTitle(todo.Title))
```

- **The title is read from the root view of the screen**: the view that the destination returns, the root of the stack,
  or the view that the `Body` of a screen component returns; `.NavigationTitle` on a view nested deeper does nothing.
  On a component at the root of the stack, the modifier works too: `NavigationStack(_home.NavigationTitle("Home"))`.
- **It follows the state it reads**: renaming the task above renames the screen, and the back button of the screen above
  it, while the user types.
- **The back button** shows the title of the screen below, or "Back" when that screen has none. A root without a title
  shows no bar at all.
- **The window keeps its own title.**

The look comes from the theme (`Theme.NavigationBar`): background, separator, height, padding, the text style of the
title, the style and label of the back button. A template draws a bar of its own from what it receives
(`NavigationBarState`: the title, the label of the back button, whether the stack can go back, and the action that goes
back). Its controls act on the stack of the bar, `Navigation` included:

```csharp
var theme = Theme.Light.WithNavigationBar(bar => bar with
{
    Template = state => HStack(
            state.CanGoBack ? Button("←", state.Back).Style(ButtonStyle.Ghost) : null,
            Text(state.Title ?? "").Font(TextStyle.Title))
        .Padding(12, 8),
});
```

## Going back

Going back removes the screen on top, as an action: the views that show the path follow, and the screen below comes back
as it was left.

| Input | Goes back |
|---|---|
| The back button of the bar | Yes |
| Alt+← (every desktop), the back button of a mouse | Yes |
| Cmd+[ on macOS, as in Finder, Safari and Xcode | Yes |
| Escape | No: it belongs to the field, the open menu or the sheet |

- **The innermost visible stack goes back**: a stack shown in the screen on top before the stack that shows it, and a
  stack in a covered screen never. Of two stacks side by side, the one that holds the focus goes back.
- **A key that a text field uses stays with the field**: Alt+← moves the caret there (by a word with Option+← on
  macOS), so it does not go back as well. Cmd+[ and the back button of the mouse go back from a field too.
- **A menu item that declares a back key keeps it** (`.Shortcut("Alt+Left")`).
- **At the root, nothing happens**, and the key goes on to the other shortcuts of the window.

An action goes back by itself with `Navigation.Back()`, or, on a path of the application, as any change of the path:
`Path.RemoveAt(Path.Count - 1)`.

## Not yet

Modal sheets (`.Sheet`) come next ([specification](../spec/navigation.md)). A link in a nested stack that pushes on an
outer stack comes later, as in SwiftUI. A swipe to go back comes with the animations of 0.4.
