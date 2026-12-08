// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Represents a stack of screens: the root, then one screen per item of a path that the application owns; the screen
/// on top is shown.
/// </summary>
/// <remarks>
/// The screens below the top one are kept, hidden: they come back as they were left. They disappear when they are
/// covered (<c>OnDisappear</c>, their tasks cancelled) and appear again when they are on top.
/// </remarks>
/// <param name="Root">The screen at the bottom of the stack, shown when the path is empty.</param>
public sealed record NavigationStackView(View Root) : View
{
    /// <summary>
    /// Gets the scope that reads the path and returns the screens of its items, from the bottom to the top, or
    /// <see langword="null"/> when the stack has no path.
    /// </summary>
    /// <remarks>
    /// The path is read in this scope rather than in the view that declares the stack: pushing a screen does not
    /// re-evaluate that view.
    /// </remarks>
    internal ScopeView? Entries { get; init; }

    /// <summary>
    /// Gets the action that goes back, which removes the last item of the path, or <see langword="null"/> when the stack
    /// has no path.
    /// </summary>
    /// <remarks>
    /// The back button of the bar runs it, and so does the host for the back keys and the back button of the mouse.
    /// </remarks>
    internal Action? Back { get; init; }
}
