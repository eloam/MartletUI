// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using MartletUI.Hosting;
using MartletUI.State;

namespace MartletUI;

/// <summary>
/// Provides the entry point of an application: a window that displays a component, rendered by Avalonia's controls.
/// </summary>
/// <example>
/// <code>
/// MartletApp.Run&lt;TodoApp&gt;(app =&gt;
/// {
///     app.Window.Title = "Todo";
///     app.Services.AddSingleton&lt;TaskStore&gt;();
/// });
/// </code>
/// </example>
public static class MartletApp
{
    /// <summary>
    /// Shows a new instance of a component in a window with the default settings, and returns when the window closes.
    /// </summary>
    /// <typeparam name="TApp">The type of the root component.</typeparam>
    public static void Run<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TApp>()
        where TApp : Component => Run<TApp>(static _ => { });

    /// <summary>
    /// Configures an application, shows a new instance of its root component in a window, and returns when the window
    /// closes.
    /// </summary>
    /// <remarks>
    /// The root component is created by the dependency injection container: its constructor receives the services of
    /// <see cref="MartletAppBuilder.Services"/>. The container is disposed when the window closes.
    /// </remarks>
    /// <typeparam name="TApp">The type of the root component.</typeparam>
    /// <param name="configure">The function that sets what differs from the defaults: name, themes, services, error
    /// handler, window.</param>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    public static void Run<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TApp>(
        Action<MartletAppBuilder> configure)
        where TApp : Component
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new MartletAppBuilder();
        configure(builder);
        using var session = AppSession.Start<TApp>(builder);
        RunOnUiThread(() => AppBuilder
            .Configure(() => new MartletApplication(session.CreateWindow, builder.Name))
            .UsePlatformDetect()
            .StartWithClassicDesktopLifetime([]));
    }

    /// <summary>
    /// Closes the window and ends <see cref="Run{TApp}(Action{MartletAppBuilder})"/>, for example from a Quit menu item.
    /// </summary>
    public static void Quit() =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    // On Windows, Avalonia expects a single-threaded apartment for the user interface thread (OLE: clipboard, drag and
    // drop). An application written with top-level statements cannot mark its Main method [STAThread], so the interface
    // then runs on a dedicated STA thread, and Run waits for it to end. Elsewhere (macOS requires the main thread), the
    // interface runs on the calling thread.
    private static void RunOnUiThread(Action run)
    {
        if (!OperatingSystem.IsWindows() || Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            run();
            return;
        }

        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                run();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
