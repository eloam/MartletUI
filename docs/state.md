# Reactive state

A view that **reads** a piece of state subscribes to it; **changing** that state re-evaluates only the views that read
it. This is the model of `$state` in Svelte, `@State` / `@Observable` in SwiftUI and `mutableStateOf` in Jetpack Compose.

## Declaring state

| Code | Meaning |
|---|---|
| `[State] partial int Count { get; set; }` | Observed property. An initial value is allowed: `{ get; set; } = "";`. The class must be `partial`. |
| `StateList<Todo> Todos { get; } = [a, b];` | Observed list: `Add`, `Remove`, `RemoveAll`, `Move`… re-evaluate whatever iterates it. |
| `[State]` on a model class (`Todo.Done`) | Checking a task re-evaluates its row only, plus whatever counts the tasks. |
| `VStack(counter, todoList)` | A component is used like a view. It keeps its state and is re-evaluated only when needed. |
| `ForEach(todos, Row, t => t.Id)` | One scope per item; the key keeps each row's controls, focus and hover. |
| `ForEach(Tags.Bind, tag => TextField(tag))` | A binding to each item of a list of values: a row edits its item. |
| `TextField(Bind.Draft)`, `Checkbox(todo.Bind.Done)` | Two-way binding, generated for every settable `[State]` property. A binding gives the property to a control that changes it; to display the value, read the property: `Text($"{Count}")`, not `Bind.Count` (MVU019). |
| `Observe(() => …)` | Isolates part of a `Body` in its own scope without creating a component; a block is accepted: `Observe(() => { … })`. |
| `Progress();` in a block | A view method called as a statement of a block gets its own scope, like a SwiftUI subview (see [Blocks](views.md#blocks)). |

```csharp
public sealed partial class TodoList : Component
{
    [State] partial string Draft { get; set; } = "";
    StateList<Todo> Todos { get; } = [];

    public override View Body =>
        VStack(
            HStack(
                TextField(Bind.Draft, "What needs to be done?").Grow(),
                Button("Add", Add)),
            ForEach(Todos, todo => Checkbox(todo.Bind.Done, todo.Title), todo => todo.Id));

    void Add()
    {
        Todos.Add(new Todo(Draft));
        Draft = "";
    }
}

public sealed partial class Todo(string title)
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Title { get; } = title;
    [State] public partial bool Done { get; set; }
}
```

## Rules

- State can change **from anywhere**: an action, the continuation of an `await`, a timer or a background thread.
  The update is scheduled on the UI thread; no `Refresh()` call is needed.
- A `StateList` can be changed while a view or another thread enumerates it (`foreach`, LINQ, `ForEach`): the enumeration
  goes through the items as they were when it started. A loop that reads `Count` then the items, or a spread among other
  elements (`[.. Tags, "new"]`), can see a change in between: copy the list first when another thread changes it
  (`string[] copy = [.. Tags];`).
- A `Body` is **pure**: it reads state, it never changes it and performs no I/O. Changing a state that a view reads while
  a view is computed would start the update again without end: MVU018 reports it, and a change that the analyzer cannot
  see (in a method called by the `Body`) throws an `InvalidOperationException` before it happens. Change state in an
  action, in `.OnAppear(…)` or in `.Task(…)`.
- A scope whose state did not change keeps its controls as they are: its `Body` is not called again and its controls
  are not touched.
- `[State]` observes the assignment of a property, not the inside of its value: a collection changed in place
  (`Tags.Add("x")`, `Colors[0] = "red"`) does not update the view (MVU011). Use `StateList<T>`, or assign a new
  collection: `Tags = Tags.Add("x")` with an immutable one, `Colors = [.. Colors, "red"]` with an array.
- Plain fields are **not** observed. Use `[State]`, or call `Refresh()` as a last resort: it re-evaluates the
  component and the view methods that it calls in its blocks.
- A component keeps its state as long as the same instance is displayed: create it once, in a field
  (`private readonly Counter _counter = new();`), not in `Body` (MVU016).

In the sample app, clicking **+** re-evaluates one scope (the counter), typing re-evaluates one (the input row, a view
method), and checking a task re-evaluates four (the row, the progress ring, the list footer and its filter picker).

## The generator

The property code is written at compile time by a Roslyn source generator
([StateGenerator.cs](../src/MartletUI.Generators/StateGenerator.cs)), the equivalent of the Svelte compiler.
Each class gets one file for its properties (`Form.State.g.cs`) and one for its bindings (`Form.Bind.g.cs`).
It also writes the `Bind` property that exposes the bindings; it stays private when the state properties are private.

## Diagnostics

Two analyzers ([StateAnalyzer.cs](../src/MartletUI.Generators/StateAnalyzer.cs) and
[ViewBuilderAnalyzer.cs](../src/MartletUI.Generators/ViewBuilderAnalyzer.cs), for view builder blocks) report
mistakes as you type. MVU010 and MVU011 compare what a view reads with what the whole project changes: the IDE may
report them only after a build, or with the analysis of the whole solution. The IDE fixes most of them for you
(Alt+Enter in Rider, Ctrl+. in Visual Studio and VS Code):

| ID | Fix |
|---|---|
| `MVU001`, `MVU002` | **Make 'partial'**: the property and the classes that contain it |
| `MVU011` | **Use 'StateList'**: a `List<T>` field or property becomes a `StateList<T>` |
| `MVU012` | **Use the binding**: `TextField(Draft)` becomes `TextField(Bind.Draft)` |
| `MVU019` | **Read the value**: `Text(Bind.Count.ToString())` becomes `Text(Count.ToString())` |
| `MVU016` | **Keep the component in a field**: `VStack(new Counter())` becomes `VStack(_counter)` |
| `MVU014` | **Convert to 'ForEach'**, and other fixes for the blocks (see [Blocks](views.md#blocks)) |

| ID | Severity | Description |
|---|---|---|
| `MVU001` | Error | `[State]` on a property that is not `partial` |
| `MVU002` | Error | `[State]` in a class that is not `partial` |
| `MVU003` | Error | `[State]` on a property with a body, a `static` property, or a property without `get` |
| `MVU004` | Error | `Bind` or `StateBindings` declared by hand in a class that has state: these names are reserved for the generated bindings |
| `MVU010` | Warning | A field or an auto-property displayed by the view and modified, but not `[State]`: the screen would not follow |
| `MVU011` | Warning | A collection displayed by the view and changed in place (a `List<T>`, an array, a dictionary…), even as a `[State]` property: use `StateList<T>`, or assign a new collection |
| `MVU012` | Error | State passed to a control without its binding (`TextField(Name)`, `Checkbox(todo.Done)`): the message gives `Bind.Name`, `todo.Bind.Done` |
| `MVU013` | Error | A view created as a statement, whose value is not used (`Text("Title");`), or `Show(…)` outside a block: it would never be displayed |
| `MVU014` | Error | A statement of a view builder block that adds no view (a loop, a `try`, an `async` block): the message says what to write |
| `MVU015` | Warning | A `switch` statement of a block that misses values of an enumeration: these values would show nothing |
| `MVU016` | Error | A component with state created in a view (`VStack(new Counter())`): a new instance on every update loses its state |
| `MVU017` | Warning | A task given to `.Task(…)` that ignores its cancellation token: it would keep running after its view disappears |
| `MVU018` | Error | State changed, or `Refresh()` called, while a view is computed (`Count++` in `Body`): the view would update without end |
| `MVU019` | Error | A binding converted to text (`Bind.Count.ToString()`, `$"{Bind.Count}"`, `"Count: " + Bind.Count`): it shows the name of its type, not the value; read the property (`Count`) |
