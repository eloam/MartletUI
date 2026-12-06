// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Represents a row of a list as Avalonia sees it: an item of the list, kept from one update to the next by its place.
/// </summary>
/// <param name="list">The node of the list.</param>
/// <param name="slot">The place of the row, which is also the path of its view.</param>
/// <param name="view">The view of the row.</param>
internal sealed class RowEntry(Node list, string slot, ScopeView view)
{
    /// <summary>
    /// Gets the node of the list.
    /// </summary>
    public Node List { get; } = list;

    /// <summary>
    /// Gets the place of the row among the rows of the list (see <see cref="ChildSlots"/>), which is also the path of its
    /// view.
    /// </summary>
    public string Slot { get; } = slot;

    /// <summary>
    /// Gets or sets the view of the row, from the last update of the list.
    /// </summary>
    /// <remarks>
    /// A row is always a scope, re-evaluated on its own and where its errors stay: a <c>ForEach</c> row is one already,
    /// and another view is wrapped in one.
    /// </remarks>
    public ScopeView View { get; set; } = view;

    /// <summary>
    /// Gets or sets the key by which a scroll position names the row (see <see cref="ScrollPositionBinding.KeyOf"/>), or
    /// <see langword="null"/>.
    /// </summary>
    public object? Key { get; set; }
}
