# Writing views

Views are immutable records created by the factory functions of `Ui` and refined with chainable modifiers. A project that
enables implicit usings imports the factories and the namespaces of the framework in every file (see the
[README](../README.md#use-it-in-your-app)).

## Building blocks

| View | Purpose |
|---|---|
| `Text("…")` | A single line of text; a line too long for its place ends with an ellipsis (`…`) |
| `Button("OK", action)` | A push button, with an icon or any view in it (see [Icons and buttons](#icons-and-buttons)); the action can be `Action` or `Func<Task>` |
| `Icon(Icons.Trash)` | An icon, in the color and the size of the text around it |
| `Label("Delete", Icons.Trash)` | An icon followed by a title |
| `TextField(Bind.Name, "Placeholder", onSubmit)` | A single-line text field (selection, undo, input methods, context menu) |
| `Checkbox(Bind.Done, "Label")` | A checkbox with an optional label |
| `VStack(…)`, `HStack(…)` | Vertical and horizontal stacks; children as arguments or as a [block](#blocks) |
| `Toolbar(…)` | A bar of views with an optional title in its center (see [Toolbars](#toolbars)) |
| `ScrollView(…)` | Views stacked along an axis that [scroll](#scrolling) when they do not fit |
| `List(items, row)` | A scrolling list that builds only the rows in view (see [Long lists](#long-lists)) |
| `ZStack(…)` | Layers; the last child is on top and receives the clicks |
| `Group(…)` | Several views where one is expected; unfolded in place inside a stack, its modifiers applied to each child |
| `ForEach(items, row)` | One view per item, mixed freely with the other children (see [Lists](#lists)) |
| `Spacer()`, `Divider()`, `Box()` | Flexible space, separator line, empty decorated surface |
| `Canvas(d => …)` | Free drawing |
| `Native(() => new Calendar())` | Any Avalonia control |

## Stacks

Children come first; spacing and alignment are modifiers. A stack **stretches on its own** when one of its children
stretches (`Spacer()`, `.Grow()`, `.FillWidth()`), so there is no need to write `.FillWidth()` on the stack itself.

```csharp
VStack(Header(), ForEach(todos, Row), Footer())   // ForEach mixes with the other children
    .Spacing(16)                                  // otherwise, the spacing of the theme
HStack(Text("Tasks"), Spacer(), Badge())          // the spacer stretches the row, the badge goes right
ZStack(Avatar(), Badge()).Alignment(Alignment.TopRight)
```

The rules are SwiftUI's: children take their natural size, `Spacer` and `.Grow(n)` share the remaining space in
proportion, and an explicit `.Width(…)` wins over flexible children. A child that stretches never asks for more than its
share: a long text that grows is cut short with an ellipsis instead of overflowing.

```csharp
HStack(Checkbox(todo.Bind.Done), Text(todo.Title).Grow())   // a long title ends with "…" at the edge of the row
```

## Toolbars

`Toolbar` is a row that fills the width: the header of a screen, the tools of an editor, a status bar. A `Spacer()`
sends the next views to the right, and `.Title(…)` shows a title in the center.

```csharp
Toolbar(
        Button("‹ Tasks", Navigation.Back).Style(ButtonStyle.Ghost),
        Spacer(),
        Button("Delete", Delete).Style(ButtonStyle.Danger))
    .Title(todo.Title)

Toolbar(Button("Bold", Bold), Button("Italic", Italic), Spacer(), Text($"{Words} words"))   // no title
```

- **The title is centered in the bar**, even between views of different widths. When there is no room, it stays beside
  them and ends with an ellipsis. It takes the place of the first `Spacer()`, or follows the views.
- **The title can be any view**: `.Title(Text("Tasks").Bold().Foreground(ColorRole.Accent))`, `.Title(SearchField())`.
  A title on the left is a `Text` among the views.
- **The theme gives the look of every toolbar**, as for buttons
  ([What a theme contains](theming.md#what-a-theme-contains)):

  ```csharp
  theme.WithToolbar(bar => bar with
      {
          Standard = new(Background: "#1E293B", Foreground: "#FFFFFF", BorderColor: ColorRole.Accent),
          Height = 56,
          BorderWidth = new(0, 0, 0, 2),   // left, top, right, bottom: a line below the bar
          TitleStyle = TextStyle.Title,
      })
      .WithToolbarStyle("selection", new(ColorRole.Accent, ColorRole.OnAccent));

  Toolbar(…).Style("selection")            // the colors of a style of the theme
  ```

- **The modifiers of a toolbar replace the look of the theme**, for that toolbar only; its buttons keep their own style:

  ```csharp
  Toolbar(…)
      .Background("#FFE08A")               // or a role of the theme; "#00000000" for none
      .Border(ColorRole.Border).Radius(12) // a floating bar
      .Height(60).Padding(16, 0).Spacing(12)
      .Foreground(ColorRole.Accent)        // the title and the other texts
  ```

- **A template replaces the whole bar**, with any views: `.Template(t => …)`, or that of the theme
  ([Control templates](theming.md#control-templates)). The modifiers of the toolbar then go around it.

## Scrolling

`ScrollView` stacks its children like `VStack` and scrolls them when they do not fit, as in SwiftUI. It fills the space it
is given, so below a header it takes the height that is left. Its content keeps its natural height, at the top: a
`Spacer()` in it takes no space.

```csharp
VStack(Toolbar(), ScrollView(Header(), Form(), Footer()))   // the toolbar stays, the rest scrolls below it
ScrollView(() => { Header(); if (ShowDetails) Details(); })  // a block, as for a stack
ScrollView(Axis.Horizontal, ForEach(Photos, PhotoTile))     // side by side, as tall as its content
```

- **The axis comes first**, as in SwiftUI's `ScrollView(.horizontal)`: it says what the container is. Vertical is the
  default.
- **`.Spacing(n)` and `.Alignment(…)`** work as on a stack. Modifiers such as `.Padding(16)` apply around the scroll
  view; to pad the content, so that the padding scrolls with it, pad a stack inside: `ScrollView(VStack(…).Padding(16))`.
- **Every child is built**, visible or not. For a long or unbounded collection, use a [`List`](#long-lists), which builds
  only the rows in view.
- **Scroll bars** float over the content and stay thin until the pointer rests on them. Their colors, thickness and
  behavior come from the theme (`ScrollBarTheme`, see [Theming](theming.md)).

## Icons and buttons

As in SwiftUI, a button takes an icon before its text, or any view:

```csharp
Button("Delete", Icons.Trash, Delete).Style(ButtonStyle.Danger)       // an icon, then the text
Button("Delete", Icons.Trash, Delete).LabelStyle(LabelStyle.IconOnly) // the icon alone
Button(Icon(Icons.Trash), Delete)                                     // any view, then the action
Button(HStack(Text("Account"), Spacer(), Icon(Icons.Chevron)), Open)  // the icon at the right edge
Button(Next, () => { Text("Next"); Icon(Icons.Chevron); })            // the icon after the text
Button(Delete, () =>                                                  // the action, then a block: views side by side
{
    Text("Delete");
    if (Count > 0)
        Text($"({Count})").Bold();
})
```

| SwiftUI | Martlet |
|---|---|
| `Button("Delete", systemImage: "trash") { … }` | `Button("Delete", Icons.Trash, Delete)` |
| `Button(action: delete) { … }` | `Button(Delete, () => { … })` or `Button(view, Delete)` |
| `Label("Delete", systemImage: "trash")` | `Label("Delete", Icons.Trash)` |
| `Image(systemName: "trash")` | `Icon(Icons.Trash)` |
| `.labelStyle(.iconOnly)` | `.LabelStyle(LabelStyle.IconOnly)` |

- **The style of the button reaches its content**: texts and icons take its color and its font, unless they set their
  own. The background, the padding and the hover stay those of the style.
- **`.LabelStyle(…)`** is inherited: set on a row, it applies to all the labels and the buttons with an icon below it. A
  button that shows its icon alone keeps its text as its name for assistive technologies; prefer it to
  `Button(Icon(…), action)`, which has no name.
- **A view that stretches** (a row with a `Spacer()`) stretches its button.
- `NavigationLink(Label("Settings", Icons.Gear), value)` takes any view too.

SF Symbols only exist on Apple platforms: the application brings its own icons, as SVG. Paste the whole content of a file,
from any set of icons (Lucide, Feather, Heroicons, Material Symbols, Bootstrap Icons…):

```csharp
public static class Icons
{
    public static readonly Svg Check = new("""
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
          <polyline points="20 6 9 17 4 12"/>
        </svg>
        """);
}
```

- **An icon has one color**, that of the text: the colors of the SVG only tell what is painted, so a logo in several
  colors or a gradient is drawn in that single color.
- **Shapes are drawn**, filled or as lines: `path`, `circle`, `ellipse`, `rect`, `line`, `polyline` and `polygon`, alone
  or in groups, with their transforms and their opacity. Anything else is ignored: texts, images, `use`, masks, dashes
  and style sheets (`<style>`).
- **A wrong SVG is an error**, reported when the icon is displayed.
- **The theme gives the size** of icons relative to the text and their space before a title:
  `theme.WithIcon(icon => icon with { Scale = 1.4f })`.

## Blocks

A container also takes a **block**: a lambda whose view statements are its children, like a `@ViewBuilder` in SwiftUI.
Pass arguments for a fixed list of views, and write a block as soon as there is an `if`, a `switch` or a local
variable:

```csharp
VStack(() =>
{
    Header();
    if (Todos.Count == 0)
        Text("Nothing to do").Foreground(ColorRole.TextMuted);
    else
        VStack(ForEach(Todos, Row)).Spacing(0);

    switch (Filter)
    {
        case Filter.Done:
            Text($"{Todos.Count(t => t.Done)} done");
            break;
        default:
            Text($"{Todos.Count(t => !t.Done)} left");
            break;
    }

    TextField(Bind.Draft, "What needs to be done?");
})
.Spacing(16);
```

- `VStack`, `HStack`, `ZStack`, `ScrollView`, `List`, `Toolbar`, `Group`, `Observe`, `Button` (after its action) and the
  rows of `ForEach` take a block: `ForEach(todos, todo => { Row(todo); if (todo.IsLate) Badge(); })`.
- `Show(…)` adds any other view: a component, a variable, a conditional or a `switch` expression, which C# does not
  accept as statements. A `null` view adds nothing.

  ```csharp
  VStack(() =>
  {
      if (ShowCounter)
          Show(_counter);
      Show(Tab switch
      {
          Tab.Home => Home(),
          Tab.Settings => Settings(),
      });
  })
  ```

- A block runs on every update, so it describes views and nothing else, as in SwiftUI: view statements (a call that
  returns a view, with its modifiers), `Show(…)`, `if`, `switch`, local variables, `return` for an early exit, `throw`,
  a discard (`_ = …;`) and calls to `[Conditional]` methods such as `Debug.WriteLine`. MVU018 reports a change
  of state (`Count++;`), and MVU014 the rest: a loop (use `ForEach`, which keeps a row per item), a `try`, a `using`, an
  `async` block. A view created in an action (`Button("Add", () => …)`) does not belong to the block: MVU013 reports it.
- A view method that the code generated for the block cannot call is passed to `Show` too: the method of the base class
  (`Show(base.Header());`), or one with a private type in its parameters (`Show(Row(item));`). MVU014 says so.
- A `switch` statement does not check that every value of an enumeration is handled: MVU015 lists the values it
  misses. A `switch` expression given to `Show` is checked by the compiler.
- The IDE offers three fixes: **Convert to block** on a container whose arguments contain a `? :` or a `null`,
  **Wrap in 'Show'** on a component or a conditional written alone in a block (CS0201), and **Convert to 'ForEach'** on
  a `foreach` loop in a block.
- A method of the application takes a block when its parameter is marked `[ViewBuilder]`:

  ```csharp
  public static StackView Card([ViewBuilder] Action content) => VStack(content).Padding(16).Radius(10);

  Card(() => { Text("Title"); if (HasMore) Details(); });
  ```

- A reusable piece of view is a method that returns a group built by a block:
  `private View Details() => Group(() => { … })`. In a block, `Details();` adds its views to the container.
- A view method called as a statement of a block gets **its own scope**, like a SwiftUI subview: it is re-evaluated
  alone when the state it reads changes, and skipped when its caller is re-evaluated with equal arguments (compared
  with `Equals`). `Progress();` and `Progress().Padding(8);` both get one; `Progress()` passed as an argument runs at
  once. The method runs when the view is applied, not during the `Body` that calls it: a breakpoint in it stops there.

  ```csharp
  private View Progress() => Group(() =>    // re-evaluated alone when Done or Total changes
  {
      Text($"{Done}/{Total}");
      if (Done == Total)
          Text("All done");
  });

  VStack(() => { Header(); Progress(); Rows(); });   // no Observe needed
  ```

  A view method is a method of the application or of a library that returns `View` itself; the factories and the
  modifiers of the framework run at once. An argument that is a new object on every call (an action, a binding, a
  `params` array) makes the method run with its caller. `Refresh()` re-evaluates the view methods of the component too.
- `Observe(() => { … })` isolates a block written in place in its own scope.
- At compile time, the generator of the package intercepts each view statement of a block (C# interceptors) so that it
  adds its view to the block; the code runs as written, breakpoints included. A block compiled without the generator
  throws instead of showing nothing.
- Source generators do not see each other's code: the generator resolves a block with the code of `[State]`
  (`Bind.Draft`), but not with the code written by another generator. A block that uses such code shows nothing,
  without an error: read the value before the block.

## Lists

`ForEach` builds one view per item, each re-evaluated on its own. A row keeps its controls, focus and hover when the
list changes order, thanks to its key, chosen in this order:

1. the key function, when one is given: `ForEach(todos, Row, t => t.Title)`;
2. the identifier of an item that implements `IIdentifiable<TId>`, like `Identifiable` in SwiftUI;
3. otherwise the item itself: its value for a number or a string, its instance for an object.

```csharp
public sealed record Contact(int Id, string Name) : IIdentifiable<int>;

ForEach(contacts, c => Text(c.Name))   // keyed by c.Id, even when the records are rebuilt on every update
```

A key function and an identifier must be unique: two rows with the same key are an error, and the list shows its
previous content (its error, in Debug). The item itself may repeat: two equal strings, the same object twice, or
structures without `ToString` (whose text is the name of their type) take their places by their rank. Give an
identifier to items that are rebuilt on every update, such as records changed with `with` or data loaded again, so
that their rows keep their controls.

A row edits an item of a list of values (strings, numbers) through `Bind`, like `ForEach($tags)` in SwiftUI. Each
row gets a `Binding<T>` to its item, keyed by its index:

```csharp
public StateList<string> Tags { get; } = ["red", "green"];

ForEach(Tags.Bind, tag => TextField(tag))                     // typing writes Tags[i]
ForEach(Tags.Bind, tag => TextField(tag), tag => tag.Value)   // a row keeps its item instead of its index
```

`Bind` means the same everywhere: `Bind.Count` binds a state of the component, `todo.Bind.Done` a state of a model,
and `Tags.Bind[2]` the third item of a list.

When an item is removed, the rows that follow show the items that moved up. A list of objects edits their `[State]`
properties instead: `Checkbox(todo.Bind.Done)`.

### Long lists

`List` scrolls its rows and builds only those in view, as `List` in SwiftUI and `LazyColumn` in Compose: for 10,000
items, a window builds about fifteen rows, and scrolling builds the rows that come into view. Its rows follow the rules of
`ForEach`: keys, bindings, and one scope per row, so a change to an item re-evaluates its row only.

```csharp
List(Todos, TodoRow)                     // one row per item, keyed as in ForEach
List(Todos, TodoRow, todo => todo.Id)    // an explicit key
List(() =>                               // a block: each ForEach gives one row per item, any other view is one row
{
    Text("Today").Font(TextStyle.Headline);
    ForEach(Today, TodoRow);
    Text("Later").Font(TextStyle.Headline);
    ForEach(Later, TodoRow);
})
List(Axis.Horizontal, Photos, PhotoTile) // rows side by side, as tall as its rows
```

- **It fills the space it is given**, like `ScrollView`: below a header, it takes the height that is left.
- **`.Spacing(n)` and `.Alignment(…)`** work as on a stack: the space between rows (the spacing of the theme by
  default), and the place of the rows across the list, as for the children of a stack.
- **In a `ScrollView`**, between a header and a footer, a list still builds only the rows in view of the scroll view; it
  takes the height of all its rows, estimated from those measured so far.
- **A row that scrolls out of view is released**: its `.OnDisappear` runs, its `.Task` is cancelled, and its controls are
  built again when it comes back. What must survive (a check mark, a draft) belongs to the item, as a `[State]` property,
  not to the row. The row that has the focus stays built while it scrolls away, so typing still reaches its field.
- **Tab goes from row to row** as in a stack, building the next row and scrolling it into view; Shift+Tab goes back.
  Rows without a control to focus are skipped, as many as the view shows at most: past them, the focus leaves the
  list. The arrow keys are left to the controls of the rows.
- **A row that throws** shows nothing (its error, in Debug); the other rows are shown.
- **The whole collection is read** each time the parent of the list is evaluated: every item gets its key, 10 to 17 ms
  for 10,000 items; only the rows in view are computed and applied to controls.

`List` and `List<T>` of `System.Collections.Generic` live side by side: `List<Todo> visible = [.. Todos]` declares a list,
`List(visible, Row)` shows one.

### Scroll position

`.ScrollPosition(binding)` binds the key of the row at the top of a `List` or a `ScrollView` to a state, as
`scrollPosition(id:)` in SwiftUI: scrolling writes the key, and setting the key scrolls to its row, even one that is
not built yet.

```csharp
[State] public partial int? FirstVisible { get; set; }

List(Todos, TodoRow).ScrollPosition(Bind.FirstVisible)            // FirstVisible = 42 scrolls task 42 to the top

void Add(Todo todo) { Todos.Add(todo); LastShown = todo.Id; }     // in an action: the list shows the new task
List(Todos, TodoRow).ScrollPosition(Bind.LastShown, Align.End)    // at the bottom of the list

ScrollView(Intro(), Details().Key("details"), Footer())
    .ScrollPosition(Bind.Section)                                 // a string: the .Key(…) of a child
```

- **The key of a row** is the key given to `ForEach`, the `Id` of an `IIdentifiable` item, or the `.Key(…)` of another
  child. The binding has the type of the keys; the rows whose key is of another type, or that have none, are not counted.
  A nullable type holds `null` when no such row is in view.
- **The anchor** says which row the position names, and where a row goes: `Align.Start` (the default), the first row in
  view, even partly, scrolled to the top; `Align.Center`, the row at the center; `Align.End`, the last row in view,
  scrolled to the bottom. A row goes as far as the content allows: the last rows cannot reach the top.
- **Scrolling writes the key once per row** that reaches the anchor, not once per pixel. The binding is read on its own,
  as the drawing of a `Canvas`: a view that does not read the state is not computed again when the user scrolls.
- **Setting the key** in an action scrolls before the next frame, once the rows of the action are applied; from
  asynchronous code, after the updates already queued. A key set while the user scrolls wins over the row that scrolling
  reached. A key that no row has is ignored: the binding names the row at the anchor again.
- **A hidden list** has no row in view: it keeps its key, and scrolls to it when it shows.
- **In a `ScrollView`**, a list scrolls the scroll view: the position moves the nearest scroll view that scrolls.

## Modifiers

| Modifier | Effect |
|---|---|
| `.Padding(16)`, `.Padding(horizontal: 6, vertical: 4)` | Inner spacing |
| `.Width(…)`, `.Height(…)`, `.Size(w, h)` | Fixed size |
| `.FillWidth()`, `.FillHeight()`, `.Grow(n)`, `.AlignSelf(…)` | Behavior inside a stack |
| `.Spacing(n)`, `.Alignment(…)` | Space between the children of a container, and their alignment |
| `.Background(…)`, `.Border(color, width)`, `.Radius(…)` | Decoration |
| `.Foreground(…)`, `.Font(TextStyle.Title)`, `.Font("caption")`, `.FontSize(…)`, `.Bold()`, `.TextAlignment(…)` | Text |
| `.LabelStyle(LabelStyle.IconOnly)` | The parts of labels that are shown: the icon, the title or both (see [Icons and buttons](#icons-and-buttons)) |
| `.Style(…)` | Style of a button or a toolbar (see [Theming](theming.md)) |
| `.Template(state => …)` | Custom look of a control (see [Control templates](theming.md#control-templates)) |
| `.Theme(…)`, `.ColorScheme(…)` | Theme of a branch (see [Theming](theming.md)) |
| `.Zoom(Bind.Zoom)` | Zoom of the interface, on the root view (see [Zoom](windows-and-menus.md#zoom)) |
| `.OnTap(() => …)` | Makes any view clickable, with the hover overlay of the theme |
| `.NavigationLink(value)` | Makes any view push a value on the navigation stack (see [Navigation](navigation.md)) |
| `.ScrollPosition(Bind.X)` | Binds the row at the top of a `List` or a `ScrollView` to a state (see [Scroll position](#scroll-position)) |
| `.Overlay(badge, Alignment.TopRight)` | Places a view over another |
| `.Key("…")` | Identity of a view in a list: keeps its control, focus and hover |
| `.OnAppear(…)`, `.OnDisappear(…)` | Runs an action when the view enters the tree and when it leaves it (see [Lifecycle](#lifecycle)) |
| `.Task(async cancellation => …)`, `.Task(key, …)` | Runs a task while the view is displayed, cancelled when it disappears |

Modifiers also apply to components: `counter.Padding(8).Background(ColorRole.Surface)`. Named arguments remove any
ambiguity: `.Padding(horizontal: 6, vertical: 4)`. A border takes its own space, as in CSS: with
`.Padding(16).Border(…, 2)`, the content starts at 18.

Between two modifiers of the same kind, **the last one wins**, however it is written:
`Button("OK").Style("success").Style(ButtonStyle.Ghost)` is a ghost button, and
`Text("…").Font("caption").Font(TextStyle.Title)` a title.

A modifier on a `Group` applies to **each** of its children, as in SwiftUI, and the children stay in place:
`HStack(Group(a, b).Padding(8))` pads `a` and `b`, side by side. A child keeps the modifiers it sets itself. To treat
several views as one (a single background, a single padding), use a `VStack` or a `Box`. `.OnAppear` and `.Task` on a
group also run once per child. The key of a group identifies it: it is placed above the keys of its children.

## Lifecycle

A view can run an action when it appears and when it disappears, as with `.onAppear` and `.onDisappear` in SwiftUI:

```csharp
TextField(Bind.Draft).OnAppear(LoadDraft).OnDisappear(SaveDraft)
```

- The view **appears** when it enters the tree, and **disappears** when it leaves it: a branch that closes, a row
  removed from a list, a component no longer shown, a screen that another screen of a
  [navigation stack](navigation.md#covered-screens) covers, or the window that closes. An update of the `Body` does not run
  `OnAppear` again, and moving the control (into a decoration, within a reordered list) does not count.
- The actions run **after** the update, parents before their children for `OnAppear`, children before their parents
  for `OnDisappear`. A state they change schedules the next update. When the window closes, `OnDisappear` runs at once.
- An exception in an action is reported like the exception of any other action.

A view can also own a **task** for as long as it is displayed, as with `.task` in SwiftUI: the task is cancelled
when the view disappears, so nothing it started keeps running.

```csharp
Text($"Open for {Seconds} s").Task(async cancellation =>
{
    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
    while (await timer.WaitForNextTickAsync(cancellation))
        Seconds++;
})

Results().Task(Query, async cancellation => Matches = await SearchAsync(Query, cancellation))
```

- The task starts after the update, once per appearance, on the user interface thread; after an `await`, it resumes
  there. An update of the `Body` does not restart it.
- With a key, the task is cancelled and started again when the key changes (`Equals`); several values form a tuple:
  `.Task((Query, Page), …)`. A task that reads state when it starts takes that state as its key.
- Cancellation goes through the token: pass it to what the task awaits (MVU017 warns otherwise). An
  `OperationCanceledException` after cancellation is expected; another exception is reported.

## Actions and bindings

```csharp
Button("+", () => Count++)
TextField(Bind.Draft, "Name")              // reads and writes Draft
Checkbox(todo.Bind.Done)                   // reads and writes todo.Done
TextField(value, v => Value = v.Trim())    // computed value: explicit getter and setter
```

Text fields and checkboxes are **controlled**: input goes to the state, then the control shows the value of its view.
State that rejects or transforms the input has the last word.

## Asynchronous code

An action can be `async Task`. The interface updates before and after each `await`, with nothing to add.
Work that must stop when a view goes away (a timer, a subscription, a search as you type) belongs in `.Task(…)` (see
[Lifecycle](#lifecycle)).

```csharp
Button("Load", Load)

async Task Load()
{
    Loading = true;
    Items = await api.GetItemsAsync();
    Loading = false;
}
```

An asynchronous action of `Button`, `MenuItem` or `.OnTap` can also take a **cancellation token**, cancelled when the
window closes. A method whose only parameter is a token, optional or not, receives it too:

```csharp
Button("Load", async cancellation => Items = await api.GetItemsAsync(cancellation))
Button("Load", store.LoadAsync)            // Task LoadAsync(CancellationToken cancellation = default)
```

- The token belongs to the window, not to the view: the action runs on when the view that started it disappears, such
  as a dialog that closes while it saves, or a row of a `List` that scrolls out of view. To stop an action on demand,
  link your own source to it: `CancellationTokenSource.CreateLinkedTokenSource(cancellation)`.
- Pass the token to what the action awaits. An `OperationCanceledException` after the window closed is expected and not
  reported; another exception is reported, as for any action.
- A closed window is released even while an action runs on, with or without a token.
- With two overloads, `LoadAsync()` and `LoadAsync(CancellationToken)`, `Button("Load", store.LoadAsync)` is ambiguous
  (CS0121): choose with a lambda, `async cancellation => await store.LoadAsync(cancellation)`.

## Errors

An exception thrown by an action — synchronous, `async Task` or even `async void` — does not close the application.
It goes to the error handler of the application, else to its logging (`ILogger`, when it registers some), else to the
standard error output and to the debugger, prefixed with `[Martlet]`:

```csharp
MartletApp.Run<App>(app => app.OnError(error => telemetry.TrackException(error)));
```

An exception thrown by a view is reported in the same way and stays in its scope: a component, a view method called in a
block, a `ForEach` row, an `Observe` block, the drawing of a `Canvas` or the update of a `Native`. The scope keeps what it
displayed, or shows nothing if it displayed nothing yet, and the rest of the window is updated. It is computed again when
some state it read before failing changes.

In an application built in the Debug configuration, the view that fails shows its error instead: the type of the
exception, its message and the line that threw it, framed in the `Danger` color. The look comes from the theme
(`theme.WithError(…)`), and `app.ShowErrors` turns it on or off:

```csharp
MartletApp.Run<App>(app => app.ShowErrors = false);
```

## Components and conditional views

- A component with state is a class deriving from `Component`; a stateless one is just a function that returns a
  `View` (see `Card` and `Segmented` in the sample app).
- Conditional display: an `if` in a [block](#blocks); among arguments, `condition ? Text("…") : null`, and
  `condition ? Group(a, b) : null` for several views at once.
- Several views returned by a component, a `ForEach` row or an `Observe` block take their places among the children of
  the container, as in SwiftUI: in an `HStack`, `ForEach(items, item => Group(Name(item), Badge(item)))` puts every
  view side by side. A block re-evaluated alone updates its own views only; the modifiers of a component or a block
  whose content is several views apply to each of them. In a place for one control (the root of a window, a
  decoration), the views are stacked vertically.

## Layers and drawing

```csharp
// Layers: the last child is on top
ZStack(Avatar(), Text("JD"))
Avatar().Overlay(Badge(3), Alignment.TopRight)

// Drawing: fixed colors or theme roles; the area is d.Bounds
Canvas(d =>
{
    d.StrokeCircle(d.Bounds.Center, 18, ColorRole.Border, 4);
    d.Arc(d.Bounds.Center, 18, -90, 360 * progress, ColorRole.Accent, 4);
}).Size(40, 40)
```

`DrawScope` provides rectangles, circles, arcs, lines, polygons and text; `d.Context` gives access to the drawing
context for the rest (shadows, clipping). A canvas tracks the state it reads **while drawing** and redraws on its own
when that state changes. The `ProgressRing` of the sample app shows that a custom control is just a function.

## Embedding an Avalonia control

Any Avalonia control without an equivalent in the DSL can be embedded as is. It is the only API that exposes an
Avalonia type.

```csharp
using static MartletUI.AvaloniaViews;

Native(() => new Calendar(), calendar => calendar.DisplayDate = Today)   // created once, updated from the state
```

The update tracks the state it reads: it runs again on its own when that state changes.
