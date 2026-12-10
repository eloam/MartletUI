// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;

namespace MartletUI.Views;

/// <summary>
/// Provides navigation from an action: push a screen, go back, go back to the root, on the stack above the control
/// whose action runs.
/// </summary>
/// <remarks>
/// <para>
/// No path is passed by hand: a button of a screen goes back with <c>Navigation.Back()</c>, a row of a list pushes its
/// item with <c>Navigation.Push(todo)</c> or a <c>NavigationLink</c>.
/// </para>
/// <para>
/// The stack is the nearest one above the control. An action declared outside any stack, such as a menu item or a
/// shortcut of the window, acts on the stack that the back keys use: the innermost visible stack, or the one that holds
/// the focus of two side by side. An async action keeps its stack across an <see langword="await"/>, as it keeps its
/// cancellation token.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// Button("Delete", () =&gt;
/// {
///     Navigation.Back();
///     store.Remove(todo);
/// })
/// </code>
/// </example>
public static class Navigation
{
    /// <summary>
    /// Gets the handle of the stack of the action that runs.
    /// </summary>
    /// <exception cref="InvalidOperationException">No action runs (a <c>Body</c> is computed, for example), or no stack
    /// is shown.</exception>
    /// <exception cref="OperationCanceledException">The window of the action closed: an async action stops there, as
    /// when it checks its token.</exception>
    public static NavigationHandle Current
    {
        get
        {
            if (RunningAction.Current is not { } action)
            {
                throw new InvalidOperationException(
                    "'Navigation' was used outside an action. Push or go back from the action of a control, such as " +
                    "'Button(\"Open\", () => Navigation.Push(todo))', not while a view is computed.");
            }

            action.Cancellation.ThrowIfCancellationRequested();
            return action.Stack() ?? throw new InvalidOperationException(
                "'Navigation' was used by an action that has no navigation stack: no stack is shown in its window.");
        }
    }

    /// <summary>
    /// Pushes a value on the stack of the action: the destination of its type draws its screen on top.
    /// </summary>
    /// <param name="value">The value of the screen, such as the item it shows.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">No action runs, or no stack is shown.</exception>
    public static void Push(object value) => Current.Push(value);

    /// <summary>
    /// Goes back on the stack of the action: removes the screen on top. At the root, does nothing.
    /// </summary>
    /// <exception cref="InvalidOperationException">No action runs, or no stack is shown.</exception>
    public static void Back() => Current.Back();

    /// <summary>
    /// Goes back to the root of the stack of the action.
    /// </summary>
    /// <exception cref="InvalidOperationException">No action runs, or no stack is shown.</exception>
    public static void BackToRoot() => Current.BackToRoot();
}
