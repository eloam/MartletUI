// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MartletUI.Hosting;
using MartletUI.State;
using MartletUI.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MartletUI.Tests;

/// <summary>
/// The application as the system sees it, and as the builder creates it: its name, its services, its window and its
/// errors.
/// </summary>
public class ApplicationTests
{
    [Fact]
    public void The_name_of_the_application_is_its_product_name_by_default() =>
        Assert.Equal(
            Assembly.GetEntryAssembly()!.GetCustomAttribute<AssemblyProductAttribute>()!.Product,
            new MartletAppBuilder().Name);

    [AvaloniaFact]
    public void The_application_takes_the_name_of_its_options()
    {
        var application = new MartletApplication(name: "Martlet Todo");

        application.Initialize();

        Assert.Equal("Martlet Todo", application.Name);
    }

    [AvaloniaFact]
    public void The_root_receives_its_services_and_the_window_its_settings()
    {
        var builder = new MartletAppBuilder();
        builder.Services.AddSingleton<Greeting>();
        builder.Window.Title = "Builder";
        builder.Window.Width = 420;
        builder.Window.Height = 260;
        builder.Window.Resizable = false;

        using var session = AppSession.Start<GreetingProbe>(builder);
        Window window = session.CreateWindow();
        window.Show();

        Assert.Equal(("Builder", 420d, 260d, false), (window.Title, window.Width, window.Height, window.CanResize));
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Hello from a service");
        window.Close();
    }

    [Fact]
    public void Closing_the_application_disposes_its_services_even_those_that_are_only_asynchronously_disposable()
    {
        var builder = new MartletAppBuilder();
        builder.Services.AddSingleton<Greeting>();
        builder.Services.AddSingleton<AsyncResource>();
        var session = AppSession.Start<ResourceProbe>(builder);

        // The asynchronously disposable service makes a synchronous disposal of the container throw.
        session.Dispose();

        var root = (ResourceProbe)session.Root;
        Assert.True(root.Greeting.Disposed);
        Assert.True(root.Resource.Disposed);
    }

    [AvaloniaFact]
    public void The_error_handler_receives_the_errors_of_the_actions()
    {
        var errors = new List<string>();
        var builder = new MartletAppBuilder();
        builder.Services.AddSingleton<Greeting>();
        builder.OnError(error => errors.Add(error.Message));

        Window window = Show(builder, out AppSession session);
        Click(window);

        Assert.Equal(["The action failed."], errors);
        window.Close();
        session.Dispose();
    }

    [AvaloniaFact]
    public void Without_a_handler_the_errors_go_to_the_logging_of_the_application()
    {
        var logger = new ListLogger();
        var builder = new MartletAppBuilder();
        builder.Services.AddSingleton<Greeting>();
        builder.Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(logger));

        Window window = Show(builder, out AppSession session);
        Click(window);

        (LogLevel level, string category, Exception? error) = Assert.Single(logger.Entries);
        Assert.Equal((LogLevel.Error, "MartletUI", "The action failed."), (level, category, error?.Message));
        window.Close();
        session.Dispose();
    }

    [AvaloniaFact]
    public void A_handler_that_throws_falls_back_to_the_standard_error_output()
    {
        var builder = new MartletAppBuilder();
        builder.Services.AddSingleton<Greeting>();
        builder.OnError(_ => throw new InvalidOperationException("The handler failed."));
        TextWriter standardError = Console.Error;
        using var output = new StringWriter();
        Console.SetError(output);
        try
        {
            Window window = Show(builder, out AppSession session);
            Click(window);
            window.Close();
            session.Dispose();
        }
        finally
        {
            Console.SetError(standardError);
        }

        Assert.Contains("The handler failed.", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("The action failed.", output.ToString(), StringComparison.Ordinal);
    }

    private static Window Show(MartletAppBuilder builder, out AppSession session)
    {
        session = AppSession.Start<GreetingProbe>(builder);
        Window window = session.CreateWindow();
        window.Show();
        return window;
    }

    private static void Click(Window window)
    {
        window.GetVisualDescendants().OfType<Avalonia.Controls.Button>().Single().RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// A service of the tests, disposable.
    /// </summary>
    public sealed class Greeting : IDisposable
    {
        public bool Disposed { get; private set; }

        public string Text { get; } = "Hello from a service";

        public void Dispose() => Disposed = true;
    }

    /// <summary>
    /// A service that only supports asynchronous disposal.
    /// </summary>
    public sealed class AsyncResource : IAsyncDisposable
    {
        public bool Disposed { get; private set; }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// A root component that receives a service in its constructor.
    /// </summary>
    public sealed class GreetingProbe(Greeting greeting) : Component
    {
        public Greeting Greeting { get; } = greeting;

        public override View Body => Ui.VStack(Ui.Text(Greeting.Text), Ui.Button("Fail", () => throw new InvalidOperationException("The action failed.")));
    }

    /// <summary>
    /// A root component that receives a disposable service and an asynchronously disposable one.
    /// </summary>
    public sealed class ResourceProbe(Greeting greeting, AsyncResource resource) : Component
    {
        public Greeting Greeting { get; } = greeting;

        public AsyncResource Resource { get; } = resource;

        public override View Body => Ui.Text(Greeting.Text);
    }

    private sealed class ListLogger : ILogger
    {
        public List<(LogLevel Level, string Category, Exception? Error)> Entries { get; } = [];

        public string Category { get; set; } = "";

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, Category, exception));
    }

    private sealed class ListLoggerFactory(ListLogger logger) : ILoggerFactory
    {
        public void AddProvider(ILoggerProvider provider)
        {
        }

        public ILogger CreateLogger(string categoryName)
        {
            logger.Category = categoryName;
            return logger;
        }

        public void Dispose()
        {
        }
    }
}
