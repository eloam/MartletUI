// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Represents a row that Avalonia realized: a root of the reconciler, shown in its container.
/// </summary>
/// <param name="host">The container of the row.</param>
/// <param name="entry">The row.</param>
internal sealed class RowRoot(RowHost host, RowEntry entry)
{
    /// <summary>
    /// Gets the container of the row.
    /// </summary>
    public RowHost Host { get; } = host;

    /// <summary>
    /// Gets the row.
    /// </summary>
    public RowEntry Entry { get; } = entry;

    /// <summary>
    /// Gets or sets the node of the view of the row, or <see langword="null"/> before it is built.
    /// </summary>
    public Node? Node { get; set; }

    /// <summary>
    /// Gets or sets the number of the last update that visited the row.
    /// </summary>
    public int LastVisit { get; set; } = Reconciler.NeverVisited;
}
