# Contributing to Martlet

Thank you for your interest in contributing! This document explains how to build the project, the conventions the
code follows, and what a pull request needs before it can be merged.

## Reporting issues

Before opening an issue, search the existing ones. A good bug report includes the operating system, the .NET SDK
version (`dotnet --version`), a minimal component that reproduces the problem, and what you expected to happen.

## Building and testing

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and the .NET 10 runtime (the .NET 10 SDK includes
it). The packages target .NET 10, the oldest runtime that they support, and the tests run on .NET 10 and .NET 11. The
sample app alone builds with the .NET 10 SDK.

```bash
dotnet build Martlet.sln
dotnet test Martlet.sln
dotnet run --project samples/TodoDemo
```

If the sample app is running (for example in a debugger) and locks the output files, build elsewhere with
`--artifacts-path <temporary folder>`.

Continuous integration ([ci.yml](.github/workflows/ci.yml)) builds and tests every pull request on macOS, Windows
and Linux, with every warning as an error (the sample included), runs the tests on .NET 10 and .NET 11, checks the
code style, and builds an application from the packages, for .NET 10 with the oldest supported SDK and for .NET 11.

## Tests

Tests open real Avalonia windows without a screen (Avalonia.Headless) through `MartletTestHost`: they click, hover and
type through the platform input, and read texts, bounds and pixels. Put each topic in its own `*Tests.cs` file and the
small test components in `Probes/`.

[tests/MartletUI.Smoke](tests/MartletUI.Smoke/README.md) runs the sample app in a real window of the platform: it
checks that the window draws and updates, and fails if an update leaks memory. It needs a screen, so it does not run
with `dotnet test`; continuous integration runs it on macOS, Windows and Linux.

## Dependencies

The versions of the packages that the repository uses are all in [Directory.Packages.props](Directory.Packages.props)
(central package management): a project references a package without a version. Two rules keep them consistent:

- **Avalonia**: every Avalonia package takes `$(AvaloniaVersion)`. Mixed versions build, but every headless test fails;
  `PackageTests` reports it. Dependabot updates the Avalonia packages together, in one pull request.
- **Roslyn**: `$(RoslynVersion)` is the oldest compiler that runs the generators, the analyzers and the code fixes in an
  application. It is that of the oldest .NET SDK that the framework supports (5.0 for .NET 10.0.100); a newer version
  turns the generators off for the users of an older SDK (CS9057). Dependabot leaves it alone: raise it by hand,
  together with the minimum SDK in [tests/PackageConsumer/global.json](tests/PackageConsumer/global.json), with which
  continuous integration builds an application from the packages.

## Packages

The repository produces two NuGet packages: `MartletUI` (the runtime, which applications reference) and `MartletUI.Core`
(the API of views and state, with the generators, the analyzers and the code fixes in `analyzers/dotnet/cs`, and the
build rules in `buildTransitive/`). Their metadata and version live in [src/Directory.Build.props](src/Directory.Build.props).

```bash
dotnet pack Martlet.sln -c Release -o artifacts/packages
```

A build from source is version `0.2.0-dev`: `VersionPrefix` gives the number, and the suffix `dev` marks a build that
is never published. To try another suffix locally, pass it on the command line (`-p:VersionSuffix=preview.1`).

Packing compares the public API of each package with the last release, which it downloads from nuget.org
(`PackageValidationBaselineVersion`): a breaking change fails the pack with a `CP` error. Until 1.0, a minor version can
break the API; when the change is intended, declare it in the `CompatibilitySuppressions.xml` file of the project,
which the pack writes with `-p:ApiCompatGenerateSuppressionFile=true`, and commit that file. The pull request that
prepares the next release lists those changes in the changelog.

[tests/PackageConsumer](tests/PackageConsumer/README.md) is an application built from the packages alone; continuous
integration builds it on every pull request, so a package that misses a generator or a build rule fails there.

## Releasing

A version tag publishes the packages to nuget.org ([release.yml](.github/workflows/release.yml)):

```bash
git tag v0.1.0
git push origin v0.1.0
```

The tag gives the version: its number must be the `VersionPrefix` of `src/Directory.Build.props` (the workflow stops
otherwise), and what follows the dash is the suffix (`v0.1.0-preview.1` publishes the preview `0.1.0-preview.1`,
`v0.1.0` the stable `0.1.0`). The workflow builds, tests and packs the tagged commit, builds an application from the
packages, then waits for an approval of the `production` environment before it pushes them with their symbols. A
published version cannot be replaced: a fix is a new version.

Before the tag, a pull request prepares the release:

- [CHANGELOG.md](CHANGELOG.md) gets the section of the version, preview or stable, with its date, its changes and its
  known limitations, and the link that compares its tag with the previous one; the packages link to it
  (`PackageReleaseNotes`).
- For a stable version, the diagnostics move from `AnalyzerReleases.Unshipped.md` to `AnalyzerReleases.Shipped.md` (in
  `src/MartletUI.Generators`), under `## Release <version>` with the number alone (RS2007 refuses a suffix such as
  `preview.1`): the analyzers of Roslyn then report a later change to a rule that users already have. Previews leave
  them in `Unshipped.md`, as their rules can still change.

After the release, a commit moves `VersionPrefix` to the next version and the default `MartletVersion` of
[tests/PackageConsumer](tests/PackageConsumer/PackageConsumer.csproj) to its `-dev` build, sets
`PackageValidationBaselineVersion` to the released version, and deletes the `CompatibilitySuppressions.xml` files,
which declared the changes since the previous one.

Publishing uses [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing): no API key is
stored. It needs, once:

- on nuget.org, a trusted publishing policy for the owner `eloam`, the repository `MartletUI`, the workflow file
  `release.yml` and the environment `production`, for the packages `MartletUI` and `MartletUI.Core`;
- on GitHub, the environment `production`, with the maintainers as required reviewers and the secret `NUGET_USER` (the
  profile name of the nuget.org account that owns the policy, not its email address).

## Design principles

1. **Simple and intuitive**: the common case fits on one line, without `new` and without ceremony.
2. **Everything customizable**: no visual value is hard-coded; colors, sizes and control looks come from the theme.
3. **One UI dependency, hidden**: `MartletUI.Core` exposes no Avalonia type.

When in doubt about an API, look at SwiftUI and Jetpack Compose, then simplify further.

## Coding style

The repository follows Microsoft's [C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
and the [dotnet/runtime coding style](https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/coding-style.md),
for code and comments alike. [.editorconfig](.editorconfig) describes the rules and the build enforces them; run
`dotnet format Martlet.sln` to apply most of them automatically.

- Every file starts with the license header; namespaces are file-scoped; braces follow the Allman style, and an
  embedded statement without braces goes on its own line.
- Accessibility modifiers are always written. Instance fields are `_camelCase`, static fields `s_camelCase`, constants
  `PascalCase`. No `this.`; language keywords (`string`, `int`) instead of type names; `var` only when the type is
  apparent from the right-hand side.
- Members are ordered: fields, constructors, events, properties, methods; public before private.
- Asynchronous methods end with `Async` (except `async void` handlers). A method named `Dispose` implies `IDisposable`.
- Everything is in English: identifiers (named like SwiftUI: `Button`, `VStack`, `Theme`), comments and documentation.
- Comments are complete sentences, with a capital letter and a final period, on their own line above the code.
- Every public member of the libraries has XML documentation in the style of the .NET API documentation: a
  `<summary>` in the third person ("Gets or sets…", "Initializes a new instance of the X class."), then `<param>`,
  `<returns>` and `<exception>`; details go in `<remarks>` and samples in `<example>`. A missing comment is a build
  error (CS1591).

## API conventions

- One type per file; the folder gives the namespace.
- Views and themes are immutable records, customized with `with` and chainable `WithXxx` methods.
- View factories live in `Ui` (no `new` in views) and take their children first; settings go through modifiers.
- Every modifier exists in `Modifiers` (generic) **and** `ComponentModifiers` (same signature).
- A control with a value gets a `Binding<T>` overload.
- `internal` by default; a public type follows the .NET Framework Design Guidelines and is designed to last.
- Diagnostics, exceptions and logs are in English, in the style of Microsoft's messages. Logs start with `[Martlet]`.

## Quality bar

- The build treats warnings as errors, runs the .NET analyzers and enforces the code style: fix a warning, do not
  suppress it. In `samples/`, warnings stay warnings while you edit, and are fixed before a commit as well.
- No magic numbers or strings: use a named constant or a theme value.
- No dead code, legacy overloads or duplicated APIs.
- Every fixed bug comes with a test that fails without the fix.
- A workaround for a third-party limitation lives in a named method, with a comment that says what, why and when to
  remove it.

## Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/), in English: `type(scope): subject`, in the
imperative mood, without a final period, at most 72 characters. Explain what and why in the body. Mark breaking
changes with `!` and a `BREAKING CHANGE:` footer.

```
feat(avalonia): add menu bar and text field context menu
fix(reconciler): keep the caret when a field is re-rendered
refactor!: remove the legacy SDL3 and Skia engine
```

## Pull request checklist

- [ ] `dotnet test` passes and the build has no warnings (continuous integration checks both on the three systems).
- [ ] Tests cover the new behavior (and the pixels, for a visual change).
- [ ] Checked by eye in the Standard (light, dark) and Sable (light, night) themes for visual changes.
- [ ] The sample app and the documentation (`README.md`, `docs/`) are up to date.

## License

By contributing, you agree that your contributions are licensed under the [MIT license](LICENSE).
