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
using MartletUI.Views;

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
    private ScrollPositionTracker? _position;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartletList"/> class.
    /// </summary>
    public MartletList()
    {
        Theme = MartletThemes.List;
        ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel { Orientation = OrientationOf(Axis) });
    }

    /// <summary>
    /// Gets or sets the axis along which the rows are stacked and scrolled, before the list shows its rows.
    /// </summary>
    /// <remarks>
    /// The panel of the rows keeps the axis it was created with: the panel of Avalonia 12.2 builds the rows of the
    /// space it measured along the previous axis, and is not told when it changes.
    /// </remarks>
    public Primitives.Axis Axis
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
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

    /// <summary>
    /// Binds the scroll position of the list to the key of the row at an anchor, or removes the binding.
    /// </summary>
    /// <param name="binding">The scroll position that the view binds, or <see langword="null"/>.</param>
    /// <param name="targets">The rows that the position names.</param>
    /// <param name="run">The function that runs an action of the view, then updates the interface.</param>
    public void BindPosition(ScrollPositionBinding? binding, IScrollTargets targets, Action<Action?> run)
    {
        if (binding is null)
        {
            _position?.Release();
            _position = null;
        }
        else if (_position is null)
        {
            _position = new ScrollPositionTracker(this, () => _scrollView, binding, Axis, targets, run);
        }
        else
        {
            _position.Apply(binding, Axis, targets, run);
        }
    }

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

    /// <summary>
    /// Moves the focus with Tab from row to row, as in a stack, building the rows out of view; the other keys are left to
    /// the controls of the rows.
    /// </summary>
    /// <param name="e">The data of the event.</param>
    /// <remarks>
    /// The base method, which this one does not call, moves the focus with the arrows from container to container. The
    /// containers of our rows do not take the focus: looking for one that does, it built every row up to the end of the
    /// list and scrolled there.
    /// </remarks>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Tab && !e.Handled && e.Source is InputElement focused)
        {
            e.Handled = TabToNextRow(focused, e.KeyModifiers);
        }
    }

    private static Orientation OrientationOf(Primitives.Axis axis) =>
        axis == Primitives.Axis.Vertical ? Orientation.Vertical : Orientation.Horizontal;

    // The first control of a row that Tab stops at, or its last one.
    private static IInputElement? TabStopIn(Control row, bool first) =>
        first ? FocusManager.FindFirstFocusableElement(row) : FocusManager.FindLastFocusableElement(row);

    // Workaround for Avalonia 12.2: its virtualizing panel keeps the container of a row that scrolls out of view only if
    // that container is the "tab once active element" of the items control, but the items control declares the focused
    // control itself, not its container. A field that had the focus was recycled with its row and lost the focus, so the
    // keys typed next went nowhere. The container of the row is declared instead. Covered by
    // ListTests.A_focused_field_keeps_its_row_and_the_focus_when_it_scrolls_away; remove it when Avalonia declares the
    // container itself.
    private void KeepFocusedRowRealized(object? source)
    {
        if (RowOf(source) is { } row)
        {
            KeyboardNavigation.SetTabOnceActiveElement(this, row);
        }
    }

    // Workaround for Avalonia 12.2: Tab goes from row to row among the rows that the virtualizing panel has built, in the
    // order of their containers, which recycling mixes up. From the last row in view, the focus left the list; going
    // back, it jumped to rows below. Tab from the last stop of a row (Shift+Tab from the first) goes to the first stop of
    // the next row that has one (the last stop of the previous one), built and brought into view first. Rows without a
    // stop are skipped, as many as the view shows at most: past them, the focus leaves the list, as from its last row,
    // rather than build every row to the end (3.5 s for 10,000 rows of text). Covered by ListTests (Tab_and_shift_tab_…,
    // Tab_skips_…, Tab_from_the_last_…); remove it when Avalonia moves the focus in the order of the items and builds the
    // rows out of view.
    private bool TabToNextRow(InputElement focused, KeyModifiers modifiers)
    {
        bool backward = modifiers.HasFlag(KeyModifiers.Shift);
        if (RowOf(focused) is not { } row
            || !Equals(TabStopIn(row, first: backward), focused)
            || TopLevel.GetTopLevel(this)?.FocusManager is not { } focus)
        {
            return false;
        }

        int step = backward ? -1 : 1;
        int start = IndexFromContainer(row);
        int rowsInView = GetRealizedContainers().Count();
        for (int index = start + step; index >= 0 && index < ItemCount && Math.Abs(index - start) <= rowsInView; index += step)
        {
            ScrollIntoView(index);
            if (ContainerFromIndex(index) is { } container && TabStopIn(container, first: !backward) is { } stop)
            {
                return focus.Focus(stop, NavigationMethod.Tab, modifiers);
            }
        }

        return false;
    }

    // The row of this list that holds a control, and not that of a list in one of its rows.
    private RowHost? RowOf(object? source) =>
        (source as Visual)?.GetSelfAndVisualAncestors().OfType<RowHost>().FirstOrDefault(row => IndexFromContainer(row) >= 0);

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
