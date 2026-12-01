# Application builder

- **Status**: Implemented
- **Date**: 2026-12-01
- **Spike**: done (see [Spike results](#spike-results))

## Summary

Configure an application in one lambda, as ASP.NET Core does with its builder: the application (its name, its themes,
its services, its error handler) apart from its window. The root component is created by the dependency injection
container of .NET, so that it receives its services in its constructor.

```csharp
MartletApp.Run<TodoApp>(app =>
{
    app.Name = "Martlet Todo";
    app.Themes = DemoThemes.Create();
    app.Window.Title = "Todo";
    app.Window.Width = 560;
    app.Services.AddSingleton<TaskStore>();
    app.Services.AddSingleton<AppSettings>();
});

public sealed partial class TodoApp(TaskStore tasks, AppSettings settings) : Component
{
    public override View Body => …;
}
```

## Motivation

`WindowOptions` mixes the application and its window, and it cannot hold services:

```csharp
MartletApp.Run<TodoApp>(new WindowOptions
{
    ApplicationName = "Martlet Todo",   // the application
    ShowErrors = true,                   // the application
    Title = "Martlet — Todo",            // the window
    Width = 560,                         // the window
    Themes = DemoThemes.Create(),        // the application
});
```

- **No services.** An application that needs an `HttpClient`, a logger, a database or its own stores creates them by hand
  in its root component and passes them down. The libraries of .NET expect `IServiceCollection` (`AddHttpClient`,
  `AddLogging`, `AddDbContext`).
- **The root cannot take arguments.** `Run<TApp>` requires `new()`: a root that needs a store must create it.
- **Errors cannot be handled.** An exception of an action or a view is written to the standard error output; the
  application cannot log it, show it or send it (a known debt).

## Detailed design

### Entry points

```csharp
public static class MartletApp
{
    public static void Run<TApp>() where TApp : Component;
    public static void Run<TApp>(Action<MartletAppBuilder> configure) where TApp : Component;
    public static void Quit();
}
```

`Run<TApp>(string title, int width, int height, Themes? themes)`, `Run<TApp>(WindowOptions)`, `Run(Component,
WindowOptions?)` and `WindowOptions` are removed: one way to start an application (breaking change, before 0.1).

### The builder

```csharp
public sealed class MartletAppBuilder
{
    public string Name { get; set; }               // default: <Product> of the project, or its assembly name
    public Themes? Themes { get; set; }            // default: the built-in Light and Dark themes
    public bool ShowErrors { get; set; }           // default: true in Debug builds
    public WindowSettings Window { get; }          // Title, Width, Height, MinWidth, MinHeight, Resizable, Borderless,
                                                   // Maximized, Fullscreen, Zoom, ZoomShortcuts
    public IServiceCollection Services { get; }

    public void OnError(Action<Exception> handler); // errors of actions, tasks and views
}
```

- The properties are mutable: the lambda sets what differs from the defaults, as `WebApplicationBuilder` does.
- `Window` groups what belongs to the window, so that several windows can be declared later with the same settings.

### Services

- `Services` is a `ServiceCollection` of `Microsoft.Extensions.DependencyInjection`. After the lambda, Martlet builds the
  provider, creates the root with `ActivatorUtilities.CreateInstance<TApp>(provider)` (constructor injection, with the
  greediest constructor that the provider can satisfy) and shows it.
- The provider is disposed when `Run` returns, after the window closed: singletons that are `IDisposable` or
  `IAsyncDisposable` are released deterministically.
- The children of the root receive what they need from their parent, as today (`new TodoList(tasks)`): explicit, and
  testable without a container.
- The package `MartletUI` (the runtime) references `Microsoft.Extensions.DependencyInjection`; `MartletUI.Core` keeps no
  dependency.

### Errors

`app.OnError(error => logger.LogError(error, "Unexpected error"))` receives the exceptions that Martlet reports today on
the standard error output: actions (synchronous, `async Task`, `async void`), tasks of `.Task(…)`, views and drawings.
Without a handler, an application that registers logging receives them through `ILogger`; without either, the current
behavior stays (standard error output and debugger). A handler that throws falls back to the standard error output.

### Migration

```csharp
// Before
MartletApp.Run<TodoApp>(new WindowOptions { Title = "Martlet — Todo", Width = 560, Height = 720, Themes = DemoThemes.Create() });

// After
MartletApp.Run<TodoApp>(app =>
{
    app.Themes = DemoThemes.Create();
    app.Window.Title = "Martlet — Todo";
    app.Window.Width = 560;
    app.Window.Height = 720;
});
```

## Strengths

- One place for the whole configuration, in the style that .NET developers know from ASP.NET Core and MAUI.
- The libraries of the .NET ecosystem plug in as they are: `AddHttpClient`, `AddLogging`, `AddDbContext`.
- A root component with dependencies is created for us, and stays testable: a test calls its constructor.
- The error handler pays the debt of the public error API.

## Weaknesses

- The simplest call gets longer when it sets the title: `Run<App>(app => app.Window.Title = "My app")` instead of
  `Run<App>("My app")`.
- A first package dependency for the runtime (`Microsoft.Extensions.DependencyInjection`).
- Only the root receives services from the container; a deep component gets them from its parent (see
  [Unresolved questions](#unresolved-questions)).

## Risks

- **Breaking change** of the entry point. Acceptable before the first preview, which is why it belongs to 0.1.
- **Trimming and AOT**: `ActivatorUtilities` uses reflection. `Run<TApp>` would mark `TApp` with
  `[DynamicallyAccessedMembers(PublicConstructors)]`; to be checked with a trimmed build.
- **Hot reload**: the lambda runs once at startup; changing it needs a restart, as for `Program.cs` in ASP.NET Core.

## Alternatives

- **Keep `WindowOptions` and add a `Services` property.** An object initializer cannot call `AddSingleton`, and the
  application and the window would stay mixed.
- **The generic host** (`Host.CreateApplicationBuilder()` then `UseMartlet<TodoApp>()`): configuration, logging and
  hosted services for free, but heavier, and unusual for a desktop application. It can come later as an optional
  package on top of this builder.
- **A service locator** (`Services.Get<T>()` in a `Body`): hides the dependencies of a component and makes it hard to
  test.
- **Expose Avalonia's `AppBuilder`**: rejected, the API of applications does not expose Avalonia types.

## Unresolved questions

1. **Services in deep components**: an environment, as `@Environment` in SwiftUI or a `CompositionLocal` in Compose,
   for example `[Inject] partial TaskStore Tasks { get; }` filled by the generator from the provider of the host. It
   overlaps the environment for application data planned in 0.4; they will be specified together. Until then, the
   root passes what its children need.
2. **Scopes**: one service scope per window, when the application has several windows.

Decided on 2026-12-01:

- The builder is named `MartletAppBuilder`, since Avalonia already has an `AppBuilder`.
- Without `OnError`, an application that registers logging (`app.Services.AddLogging(…)`) receives the errors through
  `ILogger`; without either, they go to the standard error output and the debugger, as before. `OnError` wins over
  logging.
- No one-line overload: `Run<TApp>()` and `Run<TApp>(app => …)` are the only ways to start an application.

## Spike results

A prototype of the builder, on a copy of the framework, run on macOS on 2026-12-01 with
`Microsoft.Extensions.DependencyInjection` 10.0.0, in a real window:

```csharp
MartletApp.Run<Root>(app =>
{
    app.Name = "Spike";
    app.Window.Title = "Builder spike";
    app.Services.AddSingleton<Store>();     // IDisposable
    app.Services.AddSingleton<Greeter>();   // Greeter(Store store)
    app.OnError(error => errors.Add(error.Message));
});

public sealed class Root(Greeter greeter) : Component { … }
```

| Checked | Result |
|---|---|
| Constructor injection of the root, through a service that depends on another one | works: `Root` shows "Hello from the store" |
| `OnError` with an `async void` action that throws after an `await` | receives the exception; nothing on the standard error output |
| Disposal of the provider when the window closes | `Store.Dispose` has run when `Run` returns |
| Trimmed, self-contained build for macOS (`PublishTrimmed`) | no trim warning; the trimmed application behaves the same (45 MB) |

`Run<TApp>` marks `TApp` with `[DynamicallyAccessedMembers(PublicConstructors)]`, which is enough for the trimmer to keep
the constructor that `ActivatorUtilities` calls. The publish options belong to the project file: passed on the command
line (`dotnet publish -p:PublishTrimmed=true`), they also apply to the generators, which target .NET Standard 2.0, and
the publish fails (NETSDK1124).
