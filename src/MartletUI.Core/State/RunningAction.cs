// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.State;

/// <summary>
/// Tracks the context of the action of the user interface running on this thread (a click, a keystroke).
/// </summary>
/// <remarks>
/// An async action takes this context before its first <see langword="await"/>: it reports its errors there and
/// receives its cancellation token, whatever context its continuation runs on, without holding the host.
/// </remarks>
internal static class RunningAction
{
    /// <summary>
    /// Gets the context of the action running on this thread, or <see langword="null"/> outside an action.
    /// </summary>
    [field: ThreadStatic]
    public static ActionContext? Current { get; private set; }

    /// <summary>
    /// Runs an action of the user interface on behalf of a host.
    /// </summary>
    /// <param name="context">What the host gives to the action: where its errors go, and its cancellation token.</param>
    /// <param name="action">The action to run.</param>
    public static void Run(ActionContext context, Action action)
    {
        ActionContext? previous = Current;
        Current = context;
        try
        {
            action();
        }
        finally
        {
            Current = previous;
        }
    }
}
