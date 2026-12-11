// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using MartletUI.State;
using MartletUI.Views;
using Component = MartletUI.State.Component;

namespace MartletUI.Reconciliation;

/// <summary>
/// Represents the rows of a list as Avalonia sees them: one item per row, kept from one update to the next by its place,
/// so that Avalonia keeps the rows that stay in view, with their controls.
/// </summary>
/// <remarks>
/// <para>
/// A row takes its place as a child of a stack does (<see cref="ChildSlots"/>): by its key, by its identity (the item of a
/// <c>ForEach</c> row), or by its type and rank. Each update removes the rows that left, inserts the new ones, and moves
/// the rows that are out of order; the longest run of rows already in order stays, so moving one row moves only that
/// row.
/// </para>
/// <para>
/// Beyond <see cref="MaxIncrementalChanges"/> changes, the rows are replaced at once: each change shifts the rows after it
/// and makes Avalonia update the rows it realized, while a replacement costs one pass and recycles only the containers in
/// view.
/// </para>
/// </remarks>
/// <param name="list">The node of the list.</param>
internal sealed class RowCollection(Node list) : ObservableCollection<RowEntry>
{
    /// <summary>
    /// The most insertions, removals and moves applied one by one; beyond, the rows are replaced at once.
    /// </summary>
    public const int MaxIncrementalChanges = 256;

    // The properties that change with the items, as ObservableCollection names them.
    private const string CountName = nameof(Count);
    private const string IndexerName = "Item[]";

    private Dictionary<string, RowEntry> _bySlot = [];

    /// <summary>
    /// Gets the node of the list.
    /// </summary>
    public Node List { get; } = list;

    /// <summary>
    /// Gets or sets the scope that declares the list, or <see langword="null"/>.
    /// </summary>
    public Scope? Owner { get; set; }

    /// <summary>
    /// Gets or sets the component that declares the list, or <see langword="null"/>.
    /// </summary>
    public Component? Component { get; set; }

    /// <summary>
    /// Gets or sets the number of the last update that visited the list.
    /// </summary>
    public int LastVisit { get; set; }

    /// <summary>
    /// Gets or sets the order of the last visit among the visits of the lists of the window.
    /// </summary>
    public long Order { get; set; }

    /// <summary>
    /// Applies the children of a list: each one is a row.
    /// </summary>
    /// <param name="children">The children of the list.</param>
    /// <exception cref="InvalidOperationException">Two rows have the same key; the rows are left as they were.</exception>
    public void Update(IReadOnlyList<View> children)
    {
        var slots = new ChildSlots(List.Id);
        var wanted = new (string Slot, ScopeView View)[children.Count];
        object?[] keys = new object?[children.Count];
        var targets = new Dictionary<string, int>(children.Count);
        for (int index = 0; index < children.Count; index++)
        {
            View child = children[index];
            string slot = slots.Of(child);
            wanted[index] = (slot, child as ScopeView ?? new ScopeView(() => child));
            keys[index] = ScrollPositionBinding.KeyOf(child);
            targets.Add(slot, index);
        }

        HashSet<string> moved = OutOfOrder(targets, out int removed);
        int inserted = wanted.Length - (Count - removed);
        if (removed + inserted + moved.Count > MaxIncrementalChanges)
        {
            Replace(wanted);
        }
        else
        {
            Apply(wanted, targets, moved);
        }

        for (int index = 0; index < wanted.Length; index++)
        {
            RowEntry entry = _bySlot[wanted[index].Slot];
            entry.View = wanted[index].View;
            entry.Key = keys[index];
        }
    }

    /// <summary>
    /// Returns the position of the row that a scroll position names by a key.
    /// </summary>
    /// <param name="key">The key of the row.</param>
    /// <returns>The position of the row, or -1 if no row has the key.</returns>
    public int IndexOfKey(object key)
    {
        for (int index = 0; index < Count; index++)
        {
            if (Equals(this[index].Key, key))
            {
                return index;
            }
        }

        return -1;
    }

    // Marks a longest strictly increasing run of the values, not necessarily contiguous (patience sorting, n log n).
    private static bool[] LongestIncreasingRun(List<int> values)
    {
        // ends[k]: the index of the value that ends the run of length k + 1 with the smallest last value.
        int[] ends = new int[values.Count];
        int[] previous = new int[values.Count];
        int length = 0;
        for (int index = 0; index < values.Count; index++)
        {
            int low = 0;
            int high = length;
            while (low < high)
            {
                int middle = low + ((high - low) / 2);
                if (values[ends[middle]] < values[index])
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            previous[index] = low > 0 ? ends[low - 1] : -1;
            ends[low] = index;
            if (low == length)
            {
                length++;
            }
        }

        bool[] marked = new bool[values.Count];
        for (int index = length > 0 ? ends[length - 1] : -1; index >= 0; index = previous[index])
        {
            marked[index] = true;
        }

        return marked;
    }

    // The rows that stay but must move: those outside the longest run of rows already in order. Counts the rows that leave.
    private HashSet<string> OutOfOrder(Dictionary<string, int> targets, out int removed)
    {
        var staying = new List<RowEntry>(Count);
        var order = new List<int>(Count);
        removed = 0;
        foreach (RowEntry entry in this)
        {
            if (targets.TryGetValue(entry.Slot, out int target))
            {
                staying.Add(entry);
                order.Add(target);
            }
            else
            {
                removed++;
            }
        }

        bool[] inOrder = LongestIncreasingRun(order);
        HashSet<string> moved = [];
        for (int index = 0; index < staying.Count; index++)
        {
            if (!inOrder[index])
            {
                moved.Add(staying[index].Slot);
            }
        }

        return moved;
    }

    // Applies the changes one by one: the removals from the end, then, position by position, the insertions and moves.
    private void Apply((string Slot, ScopeView View)[] wanted, Dictionary<string, int> targets, HashSet<string> moved)
    {
        for (int index = Count - 1; index >= 0; index--)
        {
            if (!targets.ContainsKey(this[index].Slot))
            {
                _bySlot.Remove(this[index].Slot);
                RemoveAt(index);
            }
        }

        for (int target = 0; target < wanted.Length; target++)
        {
            (string slot, ScopeView view) = wanted[target];
            if (target < Count && this[target].Slot == slot)
            {
                continue;
            }

            if (!_bySlot.TryGetValue(slot, out RowEntry? entry))
            {
                entry = new RowEntry(List, slot, view);
                _bySlot.Add(slot, entry);
                Insert(target, entry);
            }
            else if (moved.Contains(slot))
            {
                Move(IndexOf(entry), target);
            }
            else
            {
                // A row in order: the rows before it are out of order and take their places later; they wait at the end.
                while (!ReferenceEquals(this[target], entry))
                {
                    Move(target, Count - 1);
                }
            }
        }
    }

    // Replaces every row at once, keeping the entries of the rows that stay: one reset of the collection.
    private void Replace((string Slot, ScopeView View)[] wanted)
    {
        CheckReentrancy();
        var bySlot = new Dictionary<string, RowEntry>(wanted.Length);
        Items.Clear();
        foreach ((string slot, ScopeView view) in wanted)
        {
            if (!_bySlot.TryGetValue(slot, out RowEntry? entry))
            {
                entry = new RowEntry(List, slot, view);
            }

            bySlot.Add(slot, entry);
            Items.Add(entry);
        }

        _bySlot = bySlot;
        OnPropertyChanged(new PropertyChangedEventArgs(CountName));
        OnPropertyChanged(new PropertyChangedEventArgs(IndexerName));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
