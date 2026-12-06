// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Threading;

namespace MartletUI.Smoke;

/// <summary>
/// Provides the calls of the driver thread to the interface thread, which owns the window and its controls.
/// </summary>
internal static class UiThread
{
    /// <summary>
    /// Runs a function on the interface thread and waits for its result.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="function">The function to run.</param>
    /// <param name="priority">The priority of the call: <see cref="DispatcherPriority.Send"/> by default, before anything
    /// queued; <see cref="DispatcherPriority.Background"/> runs it after the updates and layouts already queued.</param>
    /// <returns>The result of the function.</returns>
    public static T Invoke<T>(Func<T> function, DispatcherPriority? priority = null) =>
        Dispatcher.UIThread.Invoke(function, priority ?? DispatcherPriority.Send);

    /// <summary>
    /// Runs an action on the interface thread and waits for it to end.
    /// </summary>
    /// <param name="action">The action to run.</param>
    public static void Invoke(Action action) => Dispatcher.UIThread.Invoke(action);
}
