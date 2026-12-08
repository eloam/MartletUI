# Navigation

`NavigationStack` shows a root screen, then one screen per item of a path, as `NavigationStack` in SwiftUI and the back
stack of Compose: the last screen is on top, the others wait below it. The path is the state of the application, a
`StateList` that it owns: pushing a screen adds an item, going back removes the last one.

```csharp
public sealed partial class TodoApp(TaskStore store) : Component
{
    public StateList<Todo> Path { get; } = [];

    public override View Body => NavigationStack(Path, Home(), TodoDetail);

    private View Home() => List(store.Todos, todo => Button(todo.Title, () => Path.Add(todo)));

    private View TodoDetail(Todo todo) => VStack(
        Text(todo.Title).Font(TextStyle.Title),
        Checkbox(todo.Bind.Done, "Done"),
        Button("Back", () => Path.RemoveAt(Path.Count - 1)));
}
```

- **The path says where the user is.** There is no navigator to call: an action adds to the path, removes from it, or
  replaces it (`Path.Clear()` goes back to the root). The application can read it (which screen is shown?), test it
  without a window, save it, and restore it.
- **One function draws every screen.** Several kinds of screens are items of a closed hierarchy of records, and the
  function switches on them:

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
  })
  ```

- **An entry is identified like a `ForEach` row**: by the key function given as last argument, the `Id` of an
  `IIdentifiable` item, otherwise by the item. A screen whose item is still in the path keeps its place when the items
  below it change; two equal items fall back to their rank.
- **The path is read on its own.** Pushing and going back compute the screens that change, not the view that declares
  the stack.
- **The stack fills the space it is given**, and each screen fills the stack, as the root view fills the window.

## The state of a screen

The function that draws the screens decides where their state lives, and C# picks the right overload by itself.

- **A function that returns a view** draws a screen as `ForEach` draws a row: it is computed again when what it reads
  changes. Its state belongs to the item (`todo.Bind.Title`), and a component created there loses its state on every
  update (MVU016).
- **A function that returns a component** creates the screen of an entry, once, when the entry appears in the path,
  without following the state it reads. The component lives as long as its entry: covered, it keeps its state; removed
  from the path, it is released; pushed again, it is a new screen.

  ```csharp
  // A form with its own draft: kept while the user opens another screen and comes back, gone after Save or back.
  NavigationStack(Path, Home(), todo => new TodoEditor(todo, store))
  ```

A `switch` that mixes components and views returns a view: each arm then returns the same kind, components or views
whose state lives in the items.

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
NavigationStack(Path,
    List(store.Todos, todo => Button(todo.Title, () => Path.Add(todo))).NavigationTitle("Tasks"),
    todo => VStack(TextField(todo.Bind.Title), Checkbox(todo.Bind.Done, "Done")).NavigationTitle(todo.Title))
```

- **The title is read from the root view of the screen**: the view that the destination returns, the root of the stack,
  or the view that the `Body` of a screen component returns; `.NavigationTitle` on a view nested deeper does nothing.
  On a component at the root of the stack, the modifier works too: `NavigationStack(Path, _home.NavigationTitle("Home"),
  …)`.
- **It follows the state it reads**: renaming the task above renames the screen, and the back button of the screen above
  it, while the user types.
- **The back button** shows the title of the screen below, or "Back" when that screen has none. A root without a title
  shows no bar at all.
- **The window keeps its own title.**

The look comes from the theme (`Theme.NavigationBar`): background, separator, height, padding, the text style of the
title, the style and label of the back button. A template draws a bar of its own from what it receives
(`NavigationBarState`: the title, the label of the back button, whether the stack can go back, and the action that goes
back):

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

Going back removes the last item of the path, as an action: the views that show the path follow, and the screen below
comes back as it was left.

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

The application can go back by itself too, as any change of the path: `Path.RemoveAt(Path.Count - 1)`.

## Not yet

Modal sheets (`.Sheet`) come next ([specification](../spec/navigation.md)). A swipe to go back comes with the animations
of 0.4.
