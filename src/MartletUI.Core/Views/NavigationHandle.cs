// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Represents a navigation stack as an action sees it: pushing a value draws its screen on top, going back removes the
/// screen on top.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Navigation.Current"/> gives the handle of the stack above the control whose action runs. The handle writes
/// the path of its stack: the path that the application gives to <c>NavigationStack(path, root)</c>, or the path that
/// the stack keeps when it has none.
/// </para>
/// <para>
/// An action may keep the handle: it acts on the same stack as long as the stack is shown, and changes nothing that the
/// window shows once the stack is gone.
/// </para>
/// </remarks>
public sealed class NavigationHandle
{
    internal NavigationHandle(INavigationPath path)
    {
        Path = path;
    }

    /// <summary>
    /// Gets or sets the path that the handle writes.
    /// </summary>
    /// <remarks>
    /// A stack given another path by the application keeps its handle, which writes the new path.
    /// </remarks>
    internal INavigationPath Path { get; set; }

    /// <summary>
    /// Pushes a value on the stack: the destination of its type draws its screen on top.
    /// </summary>
    /// <param name="value">The value of the screen, such as the item it shows.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The application gave the stack a path whose items cannot hold
    /// <paramref name="value"/>.</exception>
    public void Push(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Path.Push(value);
    }

    /// <summary>
    /// Goes back: removes the screen on top. At the root, does nothing.
    /// </summary>
    public void Back() => Path.Back();

    /// <summary>
    /// Goes back to the root: removes every screen pushed on the stack.
    /// </summary>
    public void BackToRoot() => Path.Clear();
}
