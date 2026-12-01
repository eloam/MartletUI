// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using MartletUI.State;
using MartletUI.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MartletUI.Hosting;

/// <summary>
/// Represents a running application: its services, its root component and its window, built from a
/// <see cref="MartletAppBuilder"/>.
/// </summary>
/// <remarks>
/// Disposing the session disposes the container, and with it the services that it created.
/// </remarks>
internal sealed class AppSession : IDisposable
{
    private readonly MartletAppBuilder _builder;
    private readonly ServiceProvider _services;
    private readonly ErrorReporter _errors;

    private AppSession(MartletAppBuilder builder, ServiceProvider services, Component root)
    {
        _builder = builder;
        _services = services;
        Root = root;
        ILogger? logger = services.GetService<ILoggerFactory>()?.CreateLogger(ErrorReporter.LoggerCategory);
        _errors = new ErrorReporter(builder.ErrorHandlers, logger);
    }

    /// <summary>
    /// Gets the root component.
    /// </summary>
    public Component Root { get; }

    /// <summary>
    /// Builds the services of an application and creates its root component, which receives them in its constructor.
    /// </summary>
    /// <typeparam name="TApp">The type of the root component.</typeparam>
    /// <param name="builder">The configuration of the application.</param>
    /// <returns>The session.</returns>
    public static AppSession Start<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TApp>(MartletAppBuilder builder)
        where TApp : Component
    {
        ServiceProvider services = builder.Services.BuildServiceProvider();
        try
        {
            return new AppSession(builder, services, ActivatorUtilities.CreateInstance<TApp>(services));
        }
        catch
        {
            Dispose(services);
            throw;
        }
    }

    /// <summary>
    /// Creates the window of the application, which displays the root component.
    /// </summary>
    /// <returns>The window.</returns>
    public Window CreateWindow()
    {
        WindowSettings settings = _builder.Window;
        var host = new MartletHost(Root, _builder.Themes ?? Themes.Default)
        {
            Zoom = settings.Zoom,
            ZoomShortcuts = settings.ZoomShortcuts,
            ShowErrors = _builder.ShowErrors,
        };
        host.UnhandledException += _errors.Report;
        return new Window
        {
            Title = settings.Title,
            Width = settings.Width,
            Height = settings.Height,
            MinWidth = settings.MinWidth,
            MinHeight = settings.MinHeight,
            CanResize = settings.Resizable,
            WindowDecorations = settings.Borderless ? WindowDecorations.None : WindowDecorations.Full,
            WindowState = settings.Fullscreen ? WindowState.FullScreen
                : settings.Maximized ? WindowState.Maximized
                : WindowState.Normal,
            Content = host,
        };
    }

    /// <inheritdoc/>
    public void Dispose() => Dispose(_services);

    // A service that is only IAsyncDisposable makes the synchronous Dispose of the container throw: the container is
    // disposed asynchronously, waited for once the window has closed and the user interface thread is idle.
    private static void Dispose(ServiceProvider services) => services.DisposeAsync().AsTask().GetAwaiter().GetResult();
}
