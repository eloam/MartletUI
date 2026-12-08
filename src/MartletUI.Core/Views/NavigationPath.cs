// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;

namespace MartletUI.Views;

/// <summary>
/// Defines the path of a navigation stack, whatever the type of its items: what a handle writes and what the stack
/// reads.
/// </summary>
internal interface INavigationPath
{
    /// <summary>
    /// Gets the list that holds the items, to tell whether the application gave the stack another one.
    /// </summary>
    public object Source { get; }

    /// <summary>
    /// Pushes a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentException">The items of the path cannot hold <paramref name="value"/>.</exception>
    public void Push(object value);

    /// <summary>
    /// Removes the last item, if any.
    /// </summary>
    public void Back();

    /// <summary>
    /// Removes every item.
    /// </summary>
    public void Clear();

    /// <summary>
    /// Reads the items and returns one screen per item, drawn by the destination of its type, from the bottom to the top.
    /// </summary>
    /// <param name="destinations">The destinations of the stack.</param>
    /// <returns>The screens.</returns>
    public GroupView Screens(IReadOnlyList<NavigationDestination> destinations);
}

/// <summary>
/// Represents the path of a navigation stack: a list of items of type <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="items">The items: the path of the application, or the one that the stack keeps.</param>
internal sealed class NavigationPath<T>(StateList<T> items) : INavigationPath
{
    /// <inheritdoc/>
    public object Source => items;

    /// <inheritdoc/>
    public void Push(object value) => items.Add(value is T item
        ? item
        : throw new ArgumentException(
            $"The path of this navigation stack holds items of type '{typeof(T).Name}', not '{value.GetType().Name}'.",
            nameof(value)));

    /// <inheritdoc/>
    public void Back()
    {
        // A path emptied meanwhile has nothing to remove.
        if (items.Count > 0)
        {
            items.RemoveAt(items.Count - 1);
        }
    }

    /// <inheritdoc/>
    public void Clear() => items.Clear();

    /// <inheritdoc/>
    public GroupView Screens(IReadOnlyList<NavigationDestination> destinations) =>
        new([.. items.Select(item => Screen(item, destinations))]);

    // The screen of an item, a row of ForEach identified by the key of its destination. An item without a destination
    // throws when its screen is computed, which shows the error in its place.
    private static ScopeView Screen(T item, IReadOnlyList<NavigationDestination> destinations)
    {
        Type type = item?.GetType() ?? typeof(T);
        if (NavigationDestination.Find(destinations, type) is not { } destination)
        {
            return Ui.Row<T>(item, key: null, () => throw new InvalidOperationException(
                $"No destination draws the entries of type '{type.Name}' of this navigation stack. Add " +
                $"'.Destination<{type.Name}>(…)' to the stack."));
        }

        Func<T, object>? key = destination.Key is { } keyOf ? value => keyOf(value!) : null;
        ScopeView screen = Ui.Row(item, key, () => destination.Draw(item!));
        return destination.BuildsOnce ? screen with { BuildsOnce = true } : screen;
    }
}
