// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the control of <c>List</c>: an items control whose rows Avalonia realizes when they come into view, in a
/// virtualizing panel inside our scroll view.
/// </summary>
/// <remarks>
/// The items are the rows of the list. Each realized row has a container (<see cref="RowHost"/>), which the
/// <see cref="Realizer"/> fills; Avalonia recycles the containers of the rows that scroll out of view. The virtualizing
/// panel has no spacing: a margin before each row but the first spaces them.
/// </remarks>
[TemplatePart(ScrollViewPart, typeof(MartletScrollView))]
internal sealed class MartletList : ItemsControl
{
    /// <summary>
    /// The name of the scroll view in the template.
    /// </summary>
    public const string ScrollViewPart = "PART_ScrollViewer";

    private MartletScrollView? _scrollView;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartletList"/> class.
    /// </summary>
    public MartletList()
    {
        Theme = MartletThemes.List;
        ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel { Orientation = OrientationOf(Axis) });
    }

    /// <summary>
    /// Gets or sets the axis along which the rows are stacked and scrolled.
    /// </summary>
    public Primitives.Axis Axis
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                if (ItemsPanelRoot is VirtualizingStackPanel panel)
                {
                    panel.Orientation = OrientationOf(value);
                }

                ApplyToScrollView();
                ApplyToRows();
            }
        }
    } = Primitives.Axis.Vertical;

    /// <summary>
    /// Gets or sets the space between the rows.
    /// </summary>
    public double Spacing
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                ApplyToRows();
            }
        }
    }

    /// <summary>
    /// Gets or sets the alignment of the rows on the cross axis.
    /// </summary>
    public Primitives.Align CrossAlign
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                ApplyToRows();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the scroll bars float over the rows and stay thin until the pointer rests
    /// on them.
    /// </summary>
    public bool AllowAutoHide
    {
        get;
        set
        {
            field = value;
            ApplyToScrollView();
        }
    } = true;

    /// <summary>
    /// Gets or sets the look of the scroll bars.
    /// </summary>
    public ScrollBarLook? BarLook
    {
        get;
        set
        {
            field = value;
            ApplyToScrollView();
        }
    }

    /// <summary>
    /// Gets or sets the object that builds the rows that Avalonia realizes.
    /// </summary>
    public IRowRealizer? Realizer { get; set; }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _scrollView = e.NameScope.Find<MartletScrollView>(ScrollViewPart);
        ApplyToScrollView();
    }

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new RowHost();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        var row = (RowHost)container;
        Place(row, index);
        if (item is not null)
        {
            Realizer?.Realize(row, item);
        }
    }

    /// <inheritdoc/>
    protected override void ContainerIndexChangedOverride(Control container, int oldIndex, int newIndex)
    {
        base.ContainerIndexChangedOverride(container, oldIndex, newIndex);
        Place((RowHost)container, newIndex);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        Realizer?.Recycle((RowHost)container);
        base.ClearContainerForItemOverride(container);
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        KeepFocusedRowRealized(e.Source);
    }

    private static Orientation OrientationOf(Primitives.Axis axis) =>
        axis == Primitives.Axis.Vertical ? Orientation.Vertical : Orientation.Horizontal;

    // Workaround for Avalonia 12.2: its virtualizing panel keeps the container of a row that scrolls out of view only if
    // that container is the "tab once active element" of the items control, but the items control declares the focused
    // control itself, not its container. A field that had the focus was recycled with its row and lost the focus, so the
    // keys typed next went nowhere. The container of the row is declared instead. Covered by
    // ListTests.A_focused_field_keeps_its_row_and_the_focus_when_it_scrolls_away; remove it when Avalonia declares the
    // container itself.
    private void KeepFocusedRowRealized(object? source)
    {
        if (source is Visual visual && visual.FindAncestorOfType<RowHost>(includeSelf: true) is { } row)
        {
            KeyboardNavigation.SetTabOnceActiveElement(this, row);
        }
    }

    // The axis and the alignment of a row, and the space before it.
    private void Place(RowHost row, int index)
    {
        row.Axis = Axis;
        row.CrossAlign = CrossAlign;
        double space = index > 0 ? Spacing : 0;
        row.Margin = Axis == Primitives.Axis.Vertical ? new Thickness(0, space, 0, 0) : new Thickness(space, 0, 0, 0);
    }

    private void ApplyToRows()
    {
        foreach (Control container in GetRealizedContainers())
        {
            Place((RowHost)container, IndexFromContainer(container));
        }
    }

    private void ApplyToScrollView()
    {
        if (_scrollView is not null)
        {
            _scrollView.Axis = Axis;
            _scrollView.AllowAutoHide = AllowAutoHide;
            _scrollView.BarLook = BarLook;
        }
    }
}
