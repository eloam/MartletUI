// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace PackageConsumer;

/// <summary>
/// Represents the root of the application: it uses what each part of the packages provides.
/// </summary>
/// <remarks>
/// <list type="bullet">
///   <item>The generator of <c>[State]</c> writes the properties and their bindings (<c>Bind.Name</c>).</item>
///   <item>The generator of view blocks intercepts each statement of the block, which the build rules allow.</item>
///   <item>The root receives its service from the container of the application.</item>
/// </list>
/// </remarks>
/// <param name="greeting">The service that greets the user.</param>
public sealed partial class ConsumerApp(Greeting greeting) : Component
{
    /// <inheritdoc/>
    public override View Body =>
        VStack(() =>
        {
            TextField(Bind.Name, "Your name");
            Text(greeting.To(Name));
            Button("+", () => Count++);
            if (Count > 0)
                Text($"Clicked {Count} times");
            ForEach(Names, name => Text(name));
        })
        .Spacing(8)
        .Padding(24);

    [State] private partial string Name { get; set; } = "";

    [State] private partial int Count { get; set; }

    private StateList<string> Names { get; } = ["Ada", "Grace"];
}
