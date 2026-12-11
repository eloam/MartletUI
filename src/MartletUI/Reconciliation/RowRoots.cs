// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Holds the lists of a window and the rows that Avalonia realized in them.
/// </summary>
/// <remarks>
/// A realized row is a root of the reconciler, apart from the tree: Avalonia realizes it during its layout, when it comes
/// into view, and the reconciler builds it at once; the row is then visited at every update, after the tree, as long as
/// its list is in the tree and Avalonia does not recycle its container. A list is in the tree when the update visited
/// it, or kept the scope that declares it without re-evaluating it, as for the lifecycles (see
/// <see cref="LifecycleTracker"/>).
/// </remarks>
internal sealed class RowRoots
{
    private readonly Dictionary<Node, RowCollection> _lists = [];
    private readonly Dictionary<RowHost, RowRoot> _rows = [];

    /// <summary>
    /// Gets the number of the last visit of a list, which orders the visits.
    /// </summary>
    public long Visits { get; private set; }

    /// <summary>
    /// Records that the update visited a list, and returns its rows.
    /// </summary>
    /// <param name="list">The node of the list.</param>
    /// <param name="owner">The scope being reconciled, which declares the list, or <see langword="null"/>.</param>
    /// <param name="pass">The number of the update.</param>
    /// <returns>The rows of the list, created at its first visit.</returns>
    public RowCollection Visit(Node list, Scope? owner, int pass)
    {
        if (!_lists.TryGetValue(list, out RowCollection? rows))
        {
            rows = new RowCollection(list);
            _lists.Add(list, rows);
        }

        rows.Owner = owner;
        rows.LastVisit = pass;
        rows.Order = ++Visits;
        return rows;
    }

    /// <summary>
    /// Returns the component that declares a list.
    /// </summary>
    /// <param name="list">The node of the list.</param>
    /// <returns>The component, or <see langword="null"/> if the list is unknown or outside a component.</returns>
    public Component? ComponentOf(Node list) =>
        _lists.TryGetValue(list, out RowCollection? rows) ? rows.Component : null;

    /// <summary>
    /// Forgets the visits of a content that could not be displayed: its lists leave the tree with the update, unless they
    /// are visited again before.
    /// </summary>
    /// <param name="visits">The number of lists visited before this content.</param>
    public void Discard(long visits)
    {
        foreach (RowCollection rows in _lists.Values.Where(rows => rows.Order > visits))
        {
            rows.Owner = null;
            rows.LastVisit = Reconciler.NeverVisited;
        }
    }

    /// <summary>
    /// Records a row that Avalonia realized.
    /// </summary>
    /// <param name="host">The container of the row.</param>
    /// <param name="entry">The row.</param>
    /// <returns>The realized row.</returns>
    public RowRoot Add(RowHost host, RowEntry entry)
    {
        var row = new RowRoot(host, entry);
        _rows[host] = row;
        return row;
    }

    /// <summary>
    /// Forgets the row of a container that Avalonia recycles.
    /// </summary>
    /// <param name="host">The container.</param>
    /// <returns><see langword="true"/> if the container showed a row; otherwise, <see langword="false"/>.</returns>
    public bool Remove(RowHost host) => _rows.Remove(host);

    /// <summary>
    /// Returns the rows that the update has not visited yet and whose list is in the tree.
    /// </summary>
    /// <remarks>
    /// A list in a row is visited with that row: its own rows are returned once that row was visited.
    /// </remarks>
    /// <param name="pass">The number of the update.</param>
    /// <param name="isKept">The function that tells whether the update kept a scope without re-evaluating it.</param>
    /// <returns>The rows to visit.</returns>
    public List<RowRoot> Unvisited(int pass, Func<Scope?, bool> isKept) =>
        [.. _rows.Values.Where(row =>
            row.LastVisit != pass && _lists.TryGetValue(row.Entry.List, out RowCollection? rows) && IsInTree(rows, pass, isKept))];

    /// <summary>
    /// Forgets, after an update, the lists that left the tree and their rows.
    /// </summary>
    /// <param name="pass">The number of the update.</param>
    /// <param name="isKept">The function that tells whether the update kept a scope without re-evaluating it.</param>
    /// <returns>The rows forgotten, whose containers still show them.</returns>
    public List<RowRoot> Sweep(int pass, Func<Scope?, bool> isKept)
    {
        foreach (Node gone in _lists.Where(list => !IsInTree(list.Value, pass, isKept)).Select(list => list.Key).ToList())
        {
            _lists.Remove(gone);
        }

        List<RowRoot> forgotten = [.. _rows.Values.Where(row => row.LastVisit != pass)];
        foreach (RowRoot row in forgotten)
        {
            _rows.Remove(row.Host);
        }

        return forgotten;
    }

    /// <summary>
    /// Forgets every list and every row, when the window closes.
    /// </summary>
    public void Clear()
    {
        _lists.Clear();
        _rows.Clear();
    }

    private static bool IsInTree(RowCollection rows, int pass, Func<Scope?, bool> isKept) =>
        rows.LastVisit == pass || isKept(rows.Owner);
}
