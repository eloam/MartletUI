// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;

namespace MartletUI.Views;

/// <summary>
/// Represents the destination of a type on a navigation stack: the function that draws the screen of its entries.
/// </summary>
/// <param name="Type">The type of the entries that the destination draws, and of the entries of its derived types.</param>
/// <param name="Draw">The function that draws the screen of an entry.</param>
/// <param name="Key">The function that identifies an entry, or <see langword="null"/>.</param>
/// <param name="BuildsOnce">A value indicating whether the destination creates a component, once per entry.</param>
internal sealed record NavigationDestination(Type Type, Func<object, View> Draw, Func<object, object>? Key, bool BuildsOnce)
{
    /// <summary>
    /// Creates the destination of a function that returns a view, computed again with its entry.
    /// </summary>
    /// <typeparam name="T">The type of the entries.</typeparam>
    /// <param name="destination">The function that draws the screen of an entry.</param>
    /// <param name="key">The function that identifies an entry, or <see langword="null"/>.</param>
    /// <returns>The destination.</returns>
    public static NavigationDestination Of<T>(Func<T, View> destination, Func<T, object>? key) =>
        new(typeof(T), entry => destination((T)entry), KeyOf(key), BuildsOnce: false);

    /// <summary>
    /// Creates the destination of a function that creates a component, once per entry.
    /// </summary>
    /// <typeparam name="T">The type of the entries.</typeparam>
    /// <param name="screen">The function that creates the screen of an entry.</param>
    /// <param name="key">The function that identifies an entry, or <see langword="null"/>.</param>
    /// <returns>The destination.</returns>
    public static NavigationDestination Of<T>(Func<T, Component> screen, Func<T, object>? key) =>
        new(typeof(T), entry => screen((T)entry), KeyOf(key), BuildsOnce: true);

    /// <summary>
    /// Finds the destination of a type: the destination of the type itself, else of its nearest base class, else the
    /// first destination of an interface that it implements.
    /// </summary>
    /// <param name="destinations">The destinations of a stack, one per type.</param>
    /// <param name="type">The type of an entry.</param>
    /// <returns>The destination, or <see langword="null"/> when none draws the type.</returns>
    public static NavigationDestination? Find(IReadOnlyList<NavigationDestination> destinations, Type type)
    {
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            foreach (NavigationDestination destination in destinations)
            {
                if (destination.Type == current)
                {
                    return destination;
                }
            }
        }

        foreach (NavigationDestination destination in destinations)
        {
            if (destination.Type.IsAssignableFrom(type))
            {
                return destination;
            }
        }

        return null;
    }

    /// <summary>
    /// Adds a destination to those of a stack, in place of the destination of the same type, if any.
    /// </summary>
    /// <param name="destinations">The destinations of the stack.</param>
    /// <returns>The destinations with this one.</returns>
    public IReadOnlyList<NavigationDestination> AddTo(IReadOnlyList<NavigationDestination> destinations) =>
        [.. destinations.Where(destination => destination.Type != Type), this];

    private static Func<object, object>? KeyOf<T>(Func<T, object>? key) => key is null ? null : entry => key((T)entry);
}
