# Roadmap

This document describes where Martlet is heading. It is a statement of intent, not a commitment: priorities
change with feedback, and items may move between milestones or be dropped. Large features are first written as a
[specification](spec/README.md), discussed, then built.

*Last updated: December 2026.*

## Current status

Martlet is **experimental**. The core programming model is in place (components, `[State]`, view builder
blocks, fine-grained updates, themes, analyzers), and its first version, `0.1.0`, is published on
[NuGet](https://www.nuget.org/packages/MartletUI) ([changelog](CHANGELOG.md)). Continuous integration runs the tests and
the sample app on macOS, Windows and Linux. The milestones below lead to a stable 1.0.

## Milestones

### 0.1 — First preview

Make the framework usable outside this repository.

- [x] Continuous integration on macOS, Windows and Linux, running the headless tests on every pull request
- [x] Run and verify the sample app on Windows and Linux: continuous integration runs it in a real window of each
  platform ([tests/MartletUI.Smoke](tests/MartletUI.Smoke/README.md))
- [x] NuGet packages: `MartletUI`, `MartletUI.Core` (with the generators, analyzers and code fixes), validated and
  checked in continuous integration by an application built from them
- [x] Measure the memory of the engine: the sample app uses 6 MiB of managed heap and about 185 MiB of working set on
  macOS, and continuous integration fails if an update leaks (the idle CPU usage is explained: the blinking caret of a
  focused field)
- [x] Application builder: `MartletApp.Run<App>(app => { … })` with the window settings, dependency injection
  (`app.Services`) and an error handler (`app.OnError`), instead of `WindowOptions`
  ([specification](spec/application-builder.md))
- [x] Release workflow: a version tag publishes the packages, after an approval, with Trusted Publishing
- [x] Publish `0.1.0-preview.1` on NuGet
- [x] Publish `0.1.0` on NuGet, with its [changelog](CHANGELOG.md)

### 0.2 — Lists and navigation

The controls that every non-trivial application needs.

- [x] `ScrollView` ([specification](spec/scroll-view.md))
- [x] Virtualized lists: `List` ([specification](spec/scroll-view.md))
- [x] Scroll position: `.ScrollPosition(Bind.FirstVisible)`, to read and set the row at an anchor
  ([specification](spec/scroll-view.md#scroll-position))
- [x] Interface zoom declared in the root view: `.Zoom(Bind.Zoom)`, which the zoom shortcuts write
  ([specification](spec/zoom.md))
- [x] Navigation stack: `NavigationStack`, whose covered screens keep their state
  ([specification](spec/navigation.md))
- [x] Going back: the back keys and the back button of a mouse ([specification](spec/navigation.md#going-back))
- [x] Toolbar: `Toolbar`, a bar of views with an optional title, whose look comes from the theme
  ([specification](spec/navigation.md#title-and-bar))
- [x] Simple navigation: a stack that keeps its path, destinations by type, `NavigationLink` and `Navigation.Back()`
  ([specification](spec/navigation.md#addendum-simple-navigation))
- [x] Icons, in buttons and labels
- [x] Cancellation token for asynchronous actions, cancelled when the window closes
  ([specification](spec/lifecycle.md#cancelling-actions))
- [ ] Publish `0.2.0` on NuGet, with its [changelog](CHANGELOG.md)

### 0.3 — Input and media

- [ ] Input controls: `Toggle`, `Picker`, `Slider`, multiline text
- [ ] Modal sheets ([specification](spec/navigation.md#sheets))
- [ ] Context menu declared in the view
- [ ] Images
- [ ] File dialogs
- [ ] Embedded fonts
- [ ] Save the theme and the zoom chosen by the user

### 0.4 — Programming model

- [ ] An environment for the data and the services of the application, like SwiftUI's `@Environment` or React's
  context, so that a deep component gets them without its parents passing them down
  ([open question](spec/application-builder.md#unresolved-questions) of the application builder)
- [ ] An error boundary: a view of your own in place of one that fails (its errors already stay in its scope)
- [ ] Animations and transitions ([specification](spec/README.md) first)
- [ ] Accessibility: labels and roles, through the automation peers of Avalonia

### 1.0 — Stable

- [ ] API review against the .NET Framework Design Guidelines, then no breaking change without a major version
- [ ] Complete documentation and samples
- [ ] Performance budgets checked in continuous integration

## Later and under consideration

Ideas that need a specification or a spike before they are scheduled.

- Android, iOS and browser (WebAssembly) hosts
- Components created in the view (`CounterCard();` without a field, their state kept in the tree, as in SwiftUI)
- The open questions of the view builder blocks: typed builders for menus, blocks for labels and decorations,
  `Binding<T>` compared by its target ([list](spec/view-builder.md#unresolved-questions))

## Shipped

Recent work, newest first. See the [commit history](https://github.com/eloam/MartletUI/commits/main) for
details.

- [x] `0.1.0`, the first version on NuGet; packing now fails on a breaking change to the API that is not declared
- [x] The sample app runs in a real window on macOS, Windows and Linux in continuous integration, which fails if an
  update leaks memory
- [x] The tests run on .NET 11 as well as .NET 10
- [x] Release workflow: `git tag v0.1.0-preview.1` publishes the packages, with Trusted Publishing
- [x] NuGet packages, checked by an application built from them on every pull request
- [x] Application builder: `MartletApp.Run<App>(app => { … })`, with dependency injection and an error handler
- [x] Continuous integration: every pull request is built and tested on macOS, Windows and Linux
- [x] `StateList` can be changed from any thread, even while it is displayed
- [x] In Debug, a view that throws shows its error in its place
- [x] An exception in a view stays in its scope: the rest of the window is updated
- [x] State changed while a view is computed is an error (MVU018, and an exception at run time), not an endless update
- [x] Bindings to the items of a list: `ForEach(Tags.Bind, tag => TextField(tag))`
- [x] MVU011 covers every collection changed in place, `[State]` properties included
- [x] View methods called in a block get their own scope, re-evaluated alone, like SwiftUI subviews; `Observe` blocks
- [x] `Show(…)`, the MVU014 and MVU015 diagnostics, and three code fixes in the IDE
- [x] View builder blocks: `VStack(() => { … })` with `if`, `switch` and local variables
- [x] Fragments: the views of a component or a row take their places in the parent container
- [x] Group modifiers applied to each child
- [x] View lifecycle: `.OnAppear`, `.OnDisappear` and `.Task`, cancelled when the view disappears
- [x] Child identity by key, component, binding, then type and rank: controls keep their focus when a sibling appears
- [x] Rendering with Avalonia's controls, replacing the original engine

## Influencing the roadmap

- **Feedback and requests**: open an [issue](https://github.com/eloam/MartletUI/issues) describing what you
  are trying to build and what is missing.
- **Large features**: start from a [specification](spec/README.md), in the format of the C# language proposals.
- **Contributions**: see [CONTRIBUTING.md](CONTRIBUTING.md). Items of the next milestone are the most welcome.
