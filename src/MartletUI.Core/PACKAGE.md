# MartletUI.Core

The API of [Martlet](https://github.com/eloam/MartletUI), a declarative UI framework for .NET in the style of SwiftUI
and Jetpack Compose: components, `[State]`, views, modifiers and themes, with the source generators of `[State]` and of
view blocks, the analyzers and their code fixes.

This package does not depend on Avalonia: a library of components can reference it alone. **An application references
the [`MartletUI`](https://www.nuget.org/packages/MartletUI) package**, which brings this one and runs the views.

```csharp
public sealed partial class Greeting : Component
{
    [State] partial string Name { get; set; } = "";

    public override View Body =>
        VStack(
            TextField(Bind.Name, "Your name"),
            Text(Name.Length == 0 ? "Hello!" : $"Hello, {Name}!"));
}
```

> Martlet is **experimental**: until 1.0, the API can change from one version to the next.
