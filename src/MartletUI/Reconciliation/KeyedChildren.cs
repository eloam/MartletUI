// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Provides the children of a scroll view that have a key to its scroll position, with the controls of each.
/// </summary>
internal sealed class KeyedChildren : IScrollTargets
{
    private readonly List<ScrollTarget> _children;

    private KeyedChildren(List<ScrollTarget> children)
    {
        _children = children;
    }

    /// <inheritdoc/>
    public IEnumerable<ScrollTarget> Built => _children;

    /// <summary>
    /// Collects the children with a key of the stack of a scroll view, once the stack is reconciled.
    /// </summary>
    /// <param name="stack">The node of the stack.</param>
    /// <param name="children">The children of the stack, as they were reconciled.</param>
    /// <returns>The children with a key, in order.</returns>
    public static KeyedChildren Of(Node stack, IReadOnlyList<View> children)
    {
        // The children take their places in order, as the stack gave them; each one is displayed by the nodes that follow,
        // none for an empty scope, several for a scope whose views take their places among the children.
        var slots = new ChildSlots(stack.Id);
        IReadOnlyList<Node> nodes = stack.Children;
        var keyed = new List<ScrollTarget>();
        int next = 0;
        foreach (View child in children)
        {
            string place = slots.Of(child);
            var controls = new List<Control>();
            for (; next < nodes.Count && ChildSlots.Displays(place, nodes[next].Slot); next++)
            {
                controls.Add(nodes[next].Root);
            }

            if (ScrollPositionBinding.KeyOf(child) is { } key && controls.Count > 0)
            {
                keyed.Add(new ScrollTarget(key, controls));
            }
        }

        return new KeyedChildren(keyed);
    }

    /// <inheritdoc/>
    public ScrollTarget? Find(object key)
    {
        foreach (ScrollTarget child in _children)
        {
            if (Equals(child.Key, key))
            {
                return child;
            }
        }

        return null;
    }
}
