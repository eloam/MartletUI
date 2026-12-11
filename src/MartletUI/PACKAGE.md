# MartletUI

**Martlet** is a declarative UI framework for .NET: you write your user interface in C#, in the style of SwiftUI and
Jetpack Compose, and [Avalonia](https://avaloniaui.net/) renders it with its own controls, the same on Windows, macOS
and Linux. No XAML, no view models, no bindings to wire: a component is some state and a `Body`.

> Martlet is **experimental**: until 1.0, the API can change from one version to the next.

## Getting started

Create a console application, then add the package:

```bash
dotnet new console -n Counter
cd Counter
dotnet add package MartletUI
```

Replace `Program.cs`:

```csharp
MartletApp.Run<CounterApp>(app => app.Window.Title = "Counter");

public sealed partial class CounterApp : Component
{
    [State] partial int Count { get; set; }

    public override View Body =>
        HStack(() =>
        {
            Button("−", () => Count--);
            Text($"{Count}");
            Button("+", () => Count++);
            if (Count != 0)
                Button("Reset", () => Count = 0);
        })
        .Padding(24);
}
```

The package brings everything: the runtime, the API of views and state (`MartletUI.Core`), the source generators of
`[State]` and of view blocks, the analyzers and their code fixes. In a project with implicit usings (the default of new
projects), the namespaces of the framework are imported in every file.

## Documentation

The [repository](https://github.com/eloam/MartletUI) has the documentation (state, views, theming, navigation, windows
and menus), the sample application and the roadmap.
