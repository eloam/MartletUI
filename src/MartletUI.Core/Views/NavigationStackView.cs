// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Represents a stack of screens: the root, then one screen per item of its path, drawn by the destination of its type;
/// the screen on top is shown.
/// </summary>
/// <remarks>
/// <para>
/// The path is the one that the application gives, or one that the stack keeps, created with it and released with it.
/// The destinations are declared with <c>.Destination&lt;T&gt;(…)</c>, one per type.
/// </para>
/// <para>
/// The screens below the top one are kept, hidden: they come back as they were left. They disappear when they are
/// covered (<c>OnDisappear</c>, their tasks cancelled) and appear again when they are on top.
/// </para>
/// </remarks>
/// <param name="Root">The screen at the bottom of the stack, shown when the path is empty.</param>
public sealed record NavigationStackView(View Root) : View
{
    /// <summary>
    /// Gets the path that the application gives to the stack, or <see langword="null"/> when the stack keeps its own.
    /// </summary>
    internal INavigationPath? Path { get; init; }

    /// <summary>
    /// Gets the destinations of the stack, one per type of entry.
    /// </summary>
    internal IReadOnlyList<NavigationDestination> Destinations { get; init; } = [];
}
