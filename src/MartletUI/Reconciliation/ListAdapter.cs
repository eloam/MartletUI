// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays <c>List</c> with a <see cref="MartletList"/>: Avalonia realizes the rows that come into view, and the
/// reconciler builds each one as a root of its own (see <see cref="RowRoots"/>).
/// </summary>
internal sealed class ListAdapter : ViewAdapter<ListView, MartletList>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly ListAdapter Instance = new();

    /// <inheritdoc/>
    /// <remarks>
    /// A list that changes axis is another list: the panel of its rows cannot turn (see
    /// <see cref="MartletList.Axis"/>).
    /// </remarks>
    public override bool CanReuse(Node existing, View view) => ((ListView)existing.View).Axis == ((ListView)view).Axis;

    /// <inheritdoc/>
    protected override void Attach(Reconciler reconciler, Node node, MartletList list) => list.Realizer = reconciler;

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, MartletList list, ListView view, ViewEnvironment environment)
    {
        list.Axis = view.Axis;
        list.Spacing = view.Spacing ?? environment.Theme.Spacing;
        list.CrossAlign = view.CrossAlign;
        list.AllowAutoHide = environment.Theme.ScrollBar.AutoHide;
        list.BarLook = ScrollBarLook.Of(environment.Theme);
        RowCollection rows = reconciler.UpdateRows(node, view.Children);
        list.ItemsSource = rows;
        list.BindPosition(view.Position, new RowTargets(list, rows), reconciler.Run);
    }

    /// <summary>
    /// Returns the flexibility of a list, as in SwiftUI: it fills the space it is given, except a horizontal list, which
    /// takes the height of its rows.
    /// </summary>
    /// <param name="node">The node of the list.</param>
    /// <param name="view">The view of the list.</param>
    /// <returns>Whether the list fills the available width and height.</returns>
    protected override (bool Width, bool Height) FlexOf(Node node, ListView view) =>
        (true, view.Axis == Primitives.Axis.Vertical);
}
