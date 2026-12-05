# Scroll views and lists

- **Status**: Accepted
- **Date**: 2026-12-04
- **Spike**: done (see [Spike results](#spike-results))

## Summary

Let content scroll with `ScrollView`, and show long collections with `List`, which builds a row only when it comes
into view, as SwiftUI does with `ScrollView` and `List` and Compose with `LazyColumn`. Both are Avalonia's scroll viewer
and virtualizing panel underneath; the rows stay ordinary views, with their state, scopes and lifecycle.

```csharp
public override View Body => VStack(
    Header(),
    List(Todos, todo => TodoRow(todo)));   // 10,000 items: about 16 rows built
```

## Motivation

Content taller than the window is cut off today (a [known limitation](../CHANGELOG.md) of 0.1). And a stack builds
every row, visible or not:

```csharp
VStack(ForEach(Todos, todo => TodoRow(todo)))   // 10,000 items: 10,001 scopes, 60,012 controls,
                                                // 1.7 to 3.4 s before the first frame (spike)
```

## Detailed design

### API

```csharp
// The content scrolls; everything is built, as in a stack.
ScrollView(Header(), Form(), Footer())
ScrollView(() => { Header(); if (ShowDetails) Details(); })
ScrollView(Axis.Horizontal, HStack(Cards))                 // SwiftUI: ScrollView(.horizontal) { … }

// Rows are built when they come into view.
List(Todos, todo => TodoRow(todo))                         // key: IIdentifiable, or the index
List(Todos, todo => TodoRow(todo), todo => todo.Id)
List(() =>
{
    Text("Today");
    ForEach(Today, TodoRow);
    Text("Later");
    ForEach(Later, TodoRow);
})
List(Axis.Horizontal, Photos, photo => PhotoTile(photo))   // rows from left to right
```

- `ScrollView(params View?[])` and `ScrollView([ViewBuilder] Action)` stack their children vertically, like `VStack`,
  and scroll them. Every child is built.
- `List(params View?[])` and `List([ViewBuilder] Action)` scroll a vertical list whose rows are built on demand: each
  `ForEach` gives one row per item, and every other child is one row. `List(items, row, key)` is `List(ForEach(items,
  row, key))`.
- Both fill the space they are given, like SwiftUI's `ScrollView`: no `.FillWidth()` or `.Grow()` is needed. A
  horizontal one fills the width and takes the height of its content, as in SwiftUI.
- The content keeps its natural length, at the start: it is not stretched to the viewport, so a `Spacer` in a
  `ScrollView` takes no space, as in SwiftUI.
- An optional first argument, `Axis.Horizontal`, scrolls horizontally, as SwiftUI's `ScrollView(.horizontal)`;
  vertical is the default. Each factory has an overload with it (four for `ScrollView`, six for `List`). It is the one
  setting written before the children, as in SwiftUI: it says what the container is, as `HStack` and `VStack` do,
  rather than how it looks.
- `.Spacing(n)` sets the space between rows, `Theme.Spacing` by default, as in a stack.
- No new diagnostic.
- The view record is `ScrollViewView`: it follows the rule of the other views (`Text` → `TextView`, `VStack` →
  `StackView`), even if it reads badly; applications rarely name it.

### How it works

- **Lazy `ForEach`**: `ForEach` keeps its signature. It computes the key of every item, and builds the view of a row
  only when asked. A stack asks for every row at once, as today; a list asks for the rows that Avalonia realizes.
- **`List`** is `MartletList`, an Avalonia `ItemsControl` with a `VirtualizingStackPanel` in a `ScrollViewer`. Its items
  are the rows (key and position); each realized row has a container, `RowHost`.
- **Rows are roots of the window's reconciler**, with the id `<list>/k<key>`. A row that Avalonia realizes during
  layout is reconciled at once, then on every update after the main tree (a row whose scopes are not marked costs a
  check). When Avalonia recycles its container, the row is released by the sweep that already releases removed views. A
  new class, `RowRoots`, holds them, so the `Reconciler` does not grow.
- **The list diffs its rows by key** (`RowCollection`): absent keys are removed, new ones inserted, the others moved.
  Avalonia then keeps the realized rows that are still in view, and the controls of a kept row are reused. A row
  without a key is identified by its item, as in a stack: two equal items fall back to their position.
- **Each row is a scope**: a change to the state of an item re-evaluates its row only.
- **Lifecycle**: `.OnAppear` runs when a row is realized, `.OnDisappear` when it scrolls out of view, and its `.Task`
  is cancelled then, as in SwiftUI's `List`.
- **Focus**: the row that has the focus stays realized when it scrolls away, so typing still reaches its field.
- **Errors**: a row that throws shows nothing (its error, in Debug); the other rows are shown.

### Layout

A stack measures its children with an unbounded size on its axis today. A list needs to know its height to realize only
the visible rows, so a stack whose size is bounded now measures the children that grow (`Spacer`, `.Grow()`, a
`ScrollView` or a `List`) with their share of the space left by the others, as SwiftUI offers the remaining size to
flexible views. Arranging is unchanged.

A `List` inside a vertical `ScrollView` stays lazy: it takes the height of all its rows (estimated from the rows
measured so far), and builds only those in the visible part of the scroll view.

```csharp
ScrollView(Header(), List(Todos, TodoRow), Footer())   // lazy rows between a header and a footer
```

### Theme

`Theme.ScrollBar` (`ScrollBarTheme`): colors of the thumb (normal, hover, pressed) and of the track, thickness, corner
radius, and whether the bars hide when the pointer leaves. Our structure-only `ControlTheme` for `ScrollViewer` and
`ScrollBar` (`MartletThemes`) replaces Fluent's for scroll bars, including the one inside a text field.

As implemented: when the bars hide (`AutoHide`, the default), they float over the content, which takes the whole
width, and a hidden bar keeps a thin thumb (`CollapsedThickness`) at its outer edge, as on macOS; the thumb never gets
shorter than `MinThumbLength`. With `AutoHide = false`, the bars keep their full thickness beside the content.

### Delivery order

Each step is its own change, with its tests, and updates the sample app, `docs/` and the README:

1. **Layout** (done on 2026-12-05): a bounded stack measures its growing children with their share. Tests: the
   bounds of a growing child, and every existing layout test.
2. **`ScrollView`** (done on 2026-12-05), with arguments and a block (the generator intercepts its blocks), the axis,
   and the scroll bars from `ScrollBarTheme`. Tests: extent, scrolling, theme values, pixels. The sample app's content
   scrolls. The adapter reconciles an implicit stack as the only child of the scroll viewer, so a `ScrollView` lays
   out its children exactly as a `VStack` or an `HStack` does.
3. **Lazy `ForEach` and `List`**, with `.Spacing`. Tests: the spike's (rows built, scrolling, a change in one row, an
   insertion above, focus, errors, lifecycle), and a list in a scroll view. The task list of the sample app becomes a
   `List`; `tests/MartletUI.Smoke` scrolls a long list in a real window and measures it.
4. **Scroll position** (proposed, to be validated before it is built): `.ScrollPosition(Bind.FirstVisible)`, the key of
   the first visible row, read and written, as SwiftUI's `.scrollPosition(id:)`; it covers "scroll to this row" and
   "scroll to the end".

## Strengths

- **The common case in one line**: `List(Todos, TodoRow)`, with the names of SwiftUI.
- **Cost bounded by the window, not the collection**: 16 rows built for 10,000 items; scrolling costs the rows that come
  into view.
- **Rows are ordinary views**: state, bindings, fine-grained updates, lifecycle and errors work as elsewhere.
- **Avalonia does the hard part**: realization, recycling of containers, estimation of the extent, scroll anchoring,
  keeping the focused row, scrolling inside a scroll view.

## Weaknesses

- **A row that scrolls away loses its transient state** (caret, selection, hover), except the row that has the focus;
  its `.Task` is cancelled. State that must survive belongs to the item (`[State]` on the item, as in the spike).
- **Controls are created again** when a row comes back into view: Avalonia recycles the container only. Measured at 2 to
  5 ms per page of 16 rows (headless).
- **Every key is computed** each time the list's parent is evaluated: 4 to 7 ms per update with 10,000 items.
- **The extent is an estimate** when rows have different heights: the scroll bar can change size while scrolling.
- **Two ways to scroll a collection**: `ScrollView(ForEach(…))` builds everything; the documentation says to use `List`
  for a long or unbounded collection.

## Risks

- **Reconciling during layout**: a row realized during Avalonia's measure is reconciled at once. It works in every
  spike test (a `Body` is pure, so it changes no state); not yet tried in a real window.
- **Focus**: Avalonia 12's panel keeps a recycled container only if it is the "tab once active element" of the items
  control, which `ItemsControl` sets to the focused control itself, not its container: a row whose field had the focus
  was recycled and the field lost it. `MartletList` declares the row instead (a workaround in a named method, with a
  test, to report to Avalonia).
- **Reordering cost**: the spike moves rows one at a time (`IndexOf`): reversing 10,000 items took 200 to 600 ms. The
  implementation computes the moves from a map of the keys, or resets the rows when most of them move.
- **The name `List`** is also `System.Collections.Generic.List<T>`: `List(Items, Row)` and `List<int>` compile side by
  side (spike); explicit type arguments (`List<Todo>(…)`) are to be checked.
- **Row spacing**: Avalonia's virtualizing panel has none; the row containers get a margin instead (not in the spike).
- **Hot reload** must re-evaluate the realized rows, which are roots of their own: to verify.
- **Keyboard**: Tab and the arrow keys between rows, and Tab towards a row that is not realized: to verify.

## Alternatives

| Alternative | Example | Why not |
|---|---|---|
| Our own virtualization | A panel that realizes rows itself | Rewrites realization, estimation, anchoring and focus, which Avalonia has |
| Avalonia's `ListBox` | Selection and keyboard included | Its look and its selection model are not ours; most lists need no selection |
| A reconciler per row | A nested `Reconciler` in each container | Each would need its own pass, sweep and error reporting; one root per row in the window's reconciler reuses them |
| `LazyVStack` in a `ScrollView` (SwiftUI) | `ScrollView(LazyVStack(ForEach(…)))` | Two views for the common case; `List` does it in one, and a `List` in a `ScrollView` stays lazy |
| Lazy stacks by default | Every `VStack` virtualized | A stack must measure all its children to size itself; SwiftUI and Compose keep both kinds |
| A modifier (Compose's `verticalScroll`) | `VStack(a, b).Scrollable()` | Longer than `ScrollView(a, b)`, and a modifier would change what the view is |
| The axis as a modifier | `ScrollView(Cards()).Axis(Axis.Horizontal)` | Follows "children first", but SwiftUI writes the axis first, and it says what the container is (decided on 2026-12-04) |

## Unresolved questions

- Scrolling along both axes (a large drawing, a table), as SwiftUI's `ScrollView([.horizontal, .vertical])`: `Axis`
  has no value for both (a stack cannot have it), so the first argument would take another type, as SwiftUI's `Axis.Set`.
- Separators, selection and sections with sticky headers, as SwiftUI's `List` has: later, or never in `List`?
- Should the controls of rows be pooled by shape, if real applications find scrolling slow?

## Spike results

Done on 2026-12-04 on a copy of the repository (Avalonia 12.2.1, .NET 10, macOS, headless): lazy `ForEach`, `List`,
`RowCollection`, rows as roots of the reconciler, the layout rule, a minimal `ScrollView`, and 11 tests. All 333
existing tests pass with the lazy `ForEach` and the layout rule. Window of 400 × 300, a header above the list, rows of
a check box and a text; times vary with the tests that run in parallel.

| Check | Result |
|---|---|
| First update, 10,000 items | `List`: 26 to 158 ms, 16 rows, 17 scopes, 157 controls. `VStack(ForEach)`: 1.7 to 3.4 s, 10,001 scopes, 60,012 controls |
| Size of the list | 400 × 275 under the header, thanks to the layout rule; without it, the list is unbounded |
| Scrolling to the middle | Rows 5000 and after, 16 rows, 17 scopes; `OnAppear` and `OnDisappear` balanced |
| Scrolling through 10,000 rows by pages | 654 pages, 2.0 to 4.9 ms per page (worst 13 to 97 ms); scopes stay at 17; managed heap 33 to 39 MiB |
| A change to one item's title | 1 scope evaluated, 16 reused |
| An item inserted at the top | Shown at the top; the text of the next row is the same control |
| Insert, append, remove (10,000 items) | 4 to 7 ms per update; reversing the whole list 200 to 600 ms |
| A row that throws | 1 error; the rows around it are shown |
| A focused field scrolled out of view | Recycled, focus lost; with the workaround, kept and focused, typing reaches it |
| A `List` in a `ScrollView`, between a header and a footer | Extent 170,050 (estimated), 17 rows built; scrolled to the middle, rows 5000 and after |
| A `ScrollView` of 200 texts | Extent 4,992; the last text visible after scrolling to the end |

Lessons from the spike:

- In a template built in code, the `ItemsPresenter` needs its own `ItemsPanel`: the one of the items control is not
  passed to it, and the rows silently landed in a `StackPanel` that realized all 10,000.
- A control derived from `ScrollViewer` has no look unless it names its style key (`StyleKeyOverride`) or sets its own
  `ControlTheme`, which ours will.
- The test helpers ignore the texts inside a templated control (`MartletTestHost.Texts`): the tests of lists look for
  their texts inside the rows. Since step 2, they include the texts inside a scroll viewer.
- Our `ControlTheme` for the scroll viewer gives it a transparent background: without one, a click on a text field
  (whose text scrolls in a scroll viewer) or the wheel over a gap between two children is not hit-tested.
