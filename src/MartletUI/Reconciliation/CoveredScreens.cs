// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;

namespace MartletUI.Reconciliation;

/// <summary>
/// Records the screens of the navigation stacks that another screen covers, so that the views they declare disappear
/// while they are covered.
/// </summary>
/// <remarks>
/// A covered screen whose scopes did not change is kept without being visited by the update: its views are found by
/// their place, below the place of the screen (<see cref="ChildSlots.Contains"/>). The covered screens of a stack are
/// recorded under the scope that reads its path, and forgotten with that scope.
/// </remarks>
internal sealed class CoveredScreens
{
    private readonly Dictionary<Scope, string[]> _covered = [];

    /// <summary>
    /// Records the places of the covered screens of a stack, instead of those recorded before.
    /// </summary>
    /// <param name="stack">The scope that reads the path of the stack.</param>
    /// <param name="places">The places of the screens below the one on top.</param>
    public void Cover(Scope stack, IEnumerable<string> places)
    {
        string[] covered = [.. places];
        if (covered.Length == 0)
        {
            _covered.Remove(stack);
        }
        else
        {
            _covered[stack] = covered;
        }
    }

    /// <summary>
    /// Forgets the covered screens of a stack that left the tree.
    /// </summary>
    /// <param name="stack">The scope that reads the path of the stack.</param>
    public void Forget(Scope stack) => _covered.Remove(stack);

    /// <summary>
    /// Forgets every stack, when the window closes.
    /// </summary>
    public void Clear() => _covered.Clear();

    /// <summary>
    /// Returns whether a node is in a covered screen.
    /// </summary>
    /// <param name="id">The path of the node.</param>
    /// <returns><see langword="true"/> if a screen of a stack covers the node; otherwise, <see langword="false"/>.</returns>
    public bool Covers(string id)
    {
        foreach (string[] places in _covered.Values)
        {
            foreach (string place in places)
            {
                if (ChildSlots.Contains(place, id))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
