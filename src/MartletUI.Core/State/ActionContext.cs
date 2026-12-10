// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Views;

namespace MartletUI.State;

/// <summary>
/// Represents what an action of the user interface receives from the host that runs it: where its errors go, the token
/// cancelled when the window closes, and the navigation stack it acts on.
/// </summary>
/// <remarks>
/// None references the host: an async action that runs on after its window closed does not keep the window in memory.
/// </remarks>
/// <param name="Report">The function that reports an error of the action to the error handler of the application.</param>
/// <param name="Cancellation">The token cancelled when the window that runs the action closes.</param>
/// <param name="Navigation">The stack above the control whose action runs, or <see langword="null"/>.</param>
/// <param name="FindNavigation">The function that finds the stack of an action declared outside any stack, when it asks
/// for it, or <see langword="null"/>.</param>
internal readonly record struct ActionContext(
    Action<Exception> Report,
    CancellationToken Cancellation,
    NavigationHandle? Navigation = null,
    Func<NavigationHandle?>? FindNavigation = null)
{
    /// <summary>
    /// Gets the stack that the action acts on: the stack above its control, else the one that the host finds.
    /// </summary>
    /// <returns>The handle of the stack, or <see langword="null"/> when no stack is shown.</returns>
    public NavigationHandle? Stack() => Navigation ?? FindNavigation?.Invoke();
}
