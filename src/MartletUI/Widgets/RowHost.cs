// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the container of a realized row of a list, which Avalonia recycles from one row to another.
/// </summary>
/// <remarks>
/// The row is placed as a child of a stack (see <see cref="Panels.FlexStack"/>): it keeps its natural length on the
/// axis of the list, and is aligned or stretched on the other axis.
/// </remarks>
internal sealed class RowHost : Decorator
{
    static RowHost()
    {
        // As a panel does for its children (Panel.AffectsParentMeasure, which a decorator has not): a row that starts or
        // stops filling the cross axis, or changes its alignment, is placed again.
        foreach (AvaloniaProperty property in Panels.Flex.ChildProperties)
        {
            property.Changed.AddClassHandler<Control>((row, _) => (row.Parent as RowHost)?.InvalidateMeasure());
        }
    }

    /// <summary>
    /// Gets or sets the axis of the list.
    /// </summary>
    public Primitives.Axis Axis
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                InvalidateMeasure();
            }
        }
    } = Primitives.Axis.Vertical;

    /// <summary>
    /// Gets or sets the alignment of the row on the cross axis, unless the row sets its own.
    /// </summary>
    public Primitives.Align CrossAlign
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                InvalidateArrange();
            }
        }
    }

    private bool Vertical => Axis == Primitives.Axis.Vertical;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is not { } row)
        {
            return default;
        }

        row.Measure(Vertical
            ? new Size(availableSize.Width, double.PositiveInfinity)
            : new Size(double.PositiveInfinity, availableSize.Height));
        return row.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is { } row)
        {
            (double offset, double cross) = Panels.Flex.Place(
                Vertical ? finalSize.Width : finalSize.Height,
                Vertical ? row.DesiredSize.Width : row.DesiredSize.Height,
                Vertical ? Panels.Flex.GetFillWidth(row) : Panels.Flex.GetFillHeight(row),
                Panels.Flex.GetSelfAlign(row) ?? CrossAlign);
            row.Arrange(Vertical
                ? new Rect(offset, 0, cross, finalSize.Height)
                : new Rect(0, offset, finalSize.Width, cross));
        }

        return finalSize;
    }
}
