// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Reflection;
using MartletUI.Theming;
using Microsoft.Extensions.DependencyInjection;

namespace MartletUI;

/// <summary>
/// Represents the configuration of an application, given to <see cref="MartletApp.Run{TApp}(Action{MartletAppBuilder})"/>:
/// its name, its themes, its services, its error handler, and the settings of its window.
/// </summary>
/// <example>
/// <code>
/// MartletApp.Run&lt;TodoApp&gt;(app =&gt;
/// {
///     app.Name = "Martlet Todo";
///     app.Themes = DemoThemes.Create();
///     app.Window.Title = "Todo";
///     app.Services.AddSingleton&lt;TaskStore&gt;();
///     app.OnError(error =&gt; Console.Error.WriteLine(error));
/// });
/// </code>
/// </example>
public sealed class MartletAppBuilder
{
    // The name of an application whose entry assembly is unknown, as in a host that loads it.
    private const string DefaultName = "App";

    private readonly List<Action<Exception>> _errorHandlers = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="MartletAppBuilder"/> class, with the defaults of the application
    /// that runs.
    /// </summary>
    internal MartletAppBuilder()
    {
        var application = Assembly.GetEntryAssembly();
        Name = ProductOf(application);
        ShowErrors = IsDebugBuild(application);
    }

    /// <summary>
    /// Gets or sets the name of the application, shown by the system: in the application menu and the Dock of macOS.
    /// </summary>
    /// <remarks>
    /// By default, the product name of the application: the <c>Product</c> property of its project, which is the name of
    /// its assembly when the project does not set it.
    /// </remarks>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the theme catalog of the application, or <see langword="null"/> for the built-in Light and Dark themes.
    /// </summary>
    public Themes? Themes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a view whose code throws shows its error in its place: the type of the
    /// exception, its message and the line that threw it.
    /// </summary>
    /// <remarks>
    /// By default, errors are shown when the application is built in the Debug configuration. Otherwise, a view that
    /// throws keeps its previous content, or shows nothing. In both cases, the error is reported (see
    /// <see cref="OnError"/>), and the rest of the window is updated.
    /// </remarks>
    public bool ShowErrors { get; set; }

    /// <summary>
    /// Gets the settings of the window.
    /// </summary>
    public WindowSettings Window { get; } = new();

    /// <summary>
    /// Gets the services of the application, created by the dependency injection container of .NET: the root component
    /// receives them in its constructor.
    /// </summary>
    /// <remarks>
    /// The container is disposed when the window closes, with the services that it created.
    /// </remarks>
    public IServiceCollection Services { get; } = new ServiceCollection();

    /// <summary>
    /// Gets the functions that receive the errors of the application.
    /// </summary>
    internal IReadOnlyList<Action<Exception>> ErrorHandlers => _errorHandlers;

    /// <summary>
    /// Receives the exceptions that the application does not catch: those of actions (synchronous, <c>async Task</c>,
    /// <c>async void</c>), of tasks started with <c>.Task(…)</c>, of views and of drawings.
    /// </summary>
    /// <remarks>
    /// The application keeps running. Without a handler, the errors go to the logging of the application
    /// (<c>Services.AddLogging(…)</c>) if it has some, otherwise to the standard error output and the debugger. A handler
    /// that throws falls back to the standard error output.
    /// </remarks>
    /// <param name="handler">The function that receives each error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="handler"/> is <see langword="null"/>.</exception>
    public void OnError(Action<Exception> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _errorHandlers.Add(handler);
    }

    // The product name written by the build (the Product property of the project), or the name of the assembly.
    private static string ProductOf(Assembly? application) =>
        application?.GetCustomAttribute<AssemblyProductAttribute>()?.Product is { Length: > 0 } product
            ? product
            : application?.GetName().Name ?? DefaultName;

    // Built in the Debug configuration: the compiler asks the runtime not to optimize the code.
    private static bool IsDebugBuild(Assembly? application) =>
        application?.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled == true;
}
