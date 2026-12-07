// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Provides the rows of a list to its scroll position: those that Avalonia realized, and any other one, which the list
/// scrolls into view to build it.
/// </summary>
/// <param name="list">The control of the list.</param>
/// <param name="rows">The rows of the list.</param>
internal sealed class RowTargets(MartletList list, RowCollection rows) : IScrollTargets
{
    /// <inheritdoc/>
    public IEnumerable<ScrollTarget> Built
    {
        get
        {
            IEnumerable<(Control Container, int Index)> realized = list.GetRealizedContainers()
                .Select(container => (container, list.IndexFromContainer(container)))
                .OrderBy(row => row.Item2);
            foreach ((Control container, int index) in realized)
            {
                if (index >= 0 && index < rows.Count && rows[index].Key is { } key)
                {
                    yield return new ScrollTarget(key, [container]);
                }
            }
        }
    }

    /// <inheritdoc/>
    public ScrollTarget? Find(object key)
    {
        int index = rows.IndexOfKey(key);
        if (index < 0)
        {
            return null;
        }

        list.ScrollIntoView(index);
        return list.ContainerFromIndex(index) is { } container ? new ScrollTarget(key, [container]) : null;
    }
}
