// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.State;

/// <summary>
/// Tracks the context of the action of the user interface that runs (a click, a keystroke), across its
/// <see langword="await"/>s.
/// </summary>
/// <remarks>
/// <para>
/// An async action takes this context before its first <see langword="await"/>: it reports its errors there and
/// receives its cancellation token, whatever context its continuation runs on, without holding the host.
/// </para>
/// <para>
/// The context flows with the execution context, as an <see cref="AsyncLocal{T}"/>: the continuation of an async action
/// still knows its navigation stack (<c>await store.SaveAsync(); Navigation.Back();</c>), and so does what the action
/// starts or posts. The host posts its updates without it: a view computed after an await runs outside any action.
/// </para>
/// </remarks>
internal static class RunningAction
{
    private static readonly AsyncLocal<ActionContext?> s_current = new();

    /// <summary>
    /// Gets the context of the action that runs, or <see langword="null"/> outside an action.
    /// </summary>
    public static ActionContext? Current
    {
        get => s_current.Value;
        private set => s_current.Value = value;
    }

    /// <summary>
    /// Runs an action of the user interface on behalf of a host.
    /// </summary>
    /// <param name="context">What the host gives to the action: where its errors go, its cancellation token and its
    /// navigation stack.</param>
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
