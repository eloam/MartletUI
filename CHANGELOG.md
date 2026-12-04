# Changelog

The notable changes of each version of the `MartletUI` and `MartletUI.Core` packages. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the versions follow
[Semantic Versioning](https://semver.org/): until 1.0, a minor version (0.2, 0.3) can change the API.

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

[0.1.0]: https://github.com/eloam/MartletUI/compare/v0.1.0-preview.1...v0.1.0
[0.1.0-preview.1]: https://github.com/eloam/MartletUI/tree/v0.1.0-preview.1
