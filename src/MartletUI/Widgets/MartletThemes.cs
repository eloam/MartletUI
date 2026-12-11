// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace MartletUI.Widgets;

/// <summary>
/// Provides the look (<see cref="ControlTheme"/>) of our controls: their structure only.
/// </summary>
/// <remarks>
/// There is no color and no dimension here: the adapter of each control sets them from the resolved theme of its branch,
/// state by state (rest, hover, pressed, focus). The Fluent theme of Avalonia only serves the infrastructure (the window,
/// the menus once open).
/// </remarks>
internal static class MartletThemes
{
    // The names of the template parts that the Avalonia base classes look up (Button, TextBox, ScrollViewer, ScrollBar,
    // ItemsControl).
    private const string ContentPresenterPart = "PART_ContentPresenter";
    private const string ItemsPresenterPart = "PART_ItemsPresenter";
    private const string ScrollViewerPart = "PART_ScrollViewer";
    private const string TextPresenterPart = "PART_TextPresenter";
    private const string PageUpButtonPart = "PART_PageUpButton";
    private const string PageDownButtonPart = "PART_PageDownButton";

    // A vertical track runs from top to bottom, the reverse of its default direction.
    private static readonly FuncValueConverter<Orientation, bool> s_isVertical = new(orientation => orientation == Orientation.Vertical);

    // The focus of a button or a checkbox reached with the keyboard. Avalonia cuts it at the edges of a control that
    // clips to its bounds: the content of the template clips instead.
    private static readonly FuncTemplate<Control> s_focusRing = new(() => new FocusRing());

    // The content spans the row and the column of the bars while they hide and float over it.
    private static readonly FuncValueConverter<bool, int> s_spanUnderBars = new(autoHide => autoHide ? 2 : 1);

    /// <summary>
    /// Gets the look of a button: background, border and label on a single presenter.
    /// </summary>
    public static ControlTheme Button { get; } = new(typeof(MartletButton))
    {
        Setters =
        {
            new Setter(InputElement.CursorProperty, new Cursor(StandardCursorType.Hand)),
            new Setter(Control.FocusAdornerProperty, s_focusRing),
            new Setter(Visual.ClipToBoundsProperty, false),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<MartletButton>((_, scope) =>
                Named(scope, ContentPresenterPart, new ContentPresenter { ClipToBounds = true }
                    .Bound(ContentPresenter.BackgroundProperty, TemplatedControl.BackgroundProperty)
                    .Bound(ContentPresenter.BorderBrushProperty, TemplatedControl.BorderBrushProperty)
                    .Bound(ContentPresenter.BorderThicknessProperty, TemplatedControl.BorderThicknessProperty)
                    .Bound(ContentPresenter.CornerRadiusProperty, TemplatedControl.CornerRadiusProperty)
                    .Bound(ContentPresenter.PaddingProperty, TemplatedControl.PaddingProperty)
                    .Bound(ContentPresenter.ForegroundProperty, TemplatedControl.ForegroundProperty)
                    .Bound(ContentPresenter.ContentProperty, ContentControl.ContentProperty)
                    .Bound(ContentPresenter.ContentTemplateProperty, ContentControl.ContentTemplateProperty)
                    .Bound(ContentPresenter.HorizontalContentAlignmentProperty, ContentControl.HorizontalContentAlignmentProperty)
                    .Bound(ContentPresenter.VerticalContentAlignmentProperty, ContentControl.VerticalContentAlignmentProperty)))),
        },
    };

    /// <summary>
    /// Gets the look of a checkbox: the box drawn by the theme, then the label.
    /// </summary>
    public static ControlTheme CheckBox { get; } = new(typeof(MartletCheckBox))
    {
        Setters =
        {
            new Setter(InputElement.CursorProperty, new Cursor(StandardCursorType.Hand)),
            new Setter(Control.FocusAdornerProperty, s_focusRing),
            new Setter(Visual.ClipToBoundsProperty, false),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<MartletCheckBox>((_, scope) =>
                Named(scope, MartletCheckBox.LayoutPart, new StackPanel
                {
                    ClipToBounds = true,
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        Named(scope, MartletCheckBox.GlyphPart, new CheckGlyph { VerticalAlignment = VerticalAlignment.Center }),
                        Named(scope, ContentPresenterPart, new ContentPresenter { VerticalAlignment = VerticalAlignment.Center }
                            .Bound(ContentPresenter.ContentProperty, ContentControl.ContentProperty)
                            .Bound(ContentPresenter.ForegroundProperty, TemplatedControl.ForegroundProperty)),
                    },
                }))),
        },
    };

    /// <summary>
    /// Gets the look of a text field: the frame, then the text scrolling inside the padding, with the placeholder while
    /// the field is empty.
    /// </summary>
    /// <remarks>
    /// The structure follows the template of the <see cref="TextBox"/> of Avalonia 12 (Simple theme): a text presenter
    /// bound to the field and a scroll viewer without scroll bars, found by the base class through their names.
    /// </remarks>
    public static ControlTheme TextBox { get; } = new(typeof(MartletTextBox))
    {
        Setters =
        {
            new Setter(InputElement.CursorProperty, new Cursor(StandardCursorType.Ibeam)),
            new Setter(Control.FocusAdornerProperty, null),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<MartletTextBox>((_, scope) =>
                new Border { Child = EditingArea(scope).Bound(Layoutable.MarginProperty, TemplatedControl.PaddingProperty) }
                    .Bound(Border.BackgroundProperty, TemplatedControl.BackgroundProperty)
                    .Bound(Border.BorderBrushProperty, TemplatedControl.BorderBrushProperty)
                    .Bound(Border.BorderThicknessProperty, TemplatedControl.BorderThicknessProperty)
                    .Bound(Border.CornerRadiusProperty, TemplatedControl.CornerRadiusProperty))),
        },
    };

    /// <summary>
    /// Gets the look of a text field whose template draws its appearance: the view of the template, then the editing
    /// area, placed by <see cref="EditorLayout"/> on the <c>field.Editor</c> slot of the template.
    /// </summary>
    public static ControlTheme TemplatedTextBox { get; } = new(typeof(MartletTextBox))
    {
        Setters =
        {
            new Setter(InputElement.CursorProperty, new Cursor(StandardCursorType.Ibeam)),
            new Setter(Control.FocusAdornerProperty, null),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<MartletTextBox>((_, scope) =>
                new EditorLayout { Children = { Named(scope, MartletTextBox.CustomPart, new Decorator()), EditingArea(scope) } })),
        },
    };

    /// <summary>
    /// Gets the look of a scroll viewer: the content, and our scroll bars below it and on its right.
    /// </summary>
    /// <remarks>
    /// The structure follows the template of the <see cref="Avalonia.Controls.ScrollViewer"/> of Avalonia 12 (Fluent
    /// theme): the base class finds the presenter and the bars through their names. While the bars hide
    /// (<see cref="Avalonia.Controls.ScrollViewer.AllowAutoHide"/>), the content spans their row and column, and they
    /// float over it.
    /// </remarks>
    public static ControlTheme ScrollViewer { get; } = new(typeof(Avalonia.Controls.ScrollViewer))
    {
        Setters =
        {
            // Transparent rather than empty, so that the wheel scrolls over the gaps between the children.
            new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<Avalonia.Controls.ScrollViewer>((_, scope) =>
                new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                    RowDefinitions = new RowDefinitions("*,Auto"),
                    Children =
                    {
                        ScrollContent(scope),
                        Named(scope, MartletScrollView.HorizontalScrollBarPart, new MartletScrollBar { Orientation = Orientation.Horizontal })
                            .InCell(row: 1, column: 0),
                        Named(scope, MartletScrollView.VerticalScrollBarPart, new MartletScrollBar { Orientation = Orientation.Vertical })
                            .InCell(row: 0, column: 1),
                    },
                })),
        },
    };

    /// <summary>
    /// Gets the look of a list: our scroll view, whose content presents the rows in the panel of the list.
    /// </summary>
    /// <remarks>
    /// The presenter takes the panel of the list (<see cref="ItemsControl.ItemsPanel"/>) through a template binding: it
    /// has no panel of its own, and would otherwise stack every row in a panel that does not virtualize.
    /// </remarks>
    public static ControlTheme List { get; } = new(typeof(MartletList))
    {
        Setters =
        {
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<MartletList>((_, scope) =>
            {
                MartletScrollView scrollView =
                    Named(scope, MartletList.ScrollViewPart, new MartletScrollView { ContentFills = true });
                scrollView.Show(Named(scope, ItemsPresenterPart, new ItemsPresenter())
                    .Bound(ItemsPresenter.ItemsPanelProperty, ItemsControl.ItemsPanelProperty));
                return scrollView;
            })),
        },
    };

    /// <summary>
    /// Gets the look of a scroll bar: the track, with the thumb and the areas that scroll by a page on each side of it.
    /// </summary>
    /// <remarks>
    /// The bar has no line buttons. The base class finds the page areas through their names; the bar finds the track and
    /// the thumb to draw them (see <see cref="MartletScrollBar"/>).
    /// </remarks>
    public static ControlTheme ScrollBar { get; } = new(typeof(MartletScrollBar))
    {
        Setters =
        {
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<MartletScrollBar>((_, scope) =>
                Named(scope, MartletScrollBar.BackgroundPart, new Border
                {
                    Child = new Track
                    {
                        Thumb = Named(scope, MartletScrollBar.ThumbPart, new Thumb { Theme = ScrollThumb }),
                        DecreaseButton = Named(scope, PageUpButtonPart, new RepeatButton { Theme = ScrollPage }),
                        IncreaseButton = Named(scope, PageDownButtonPart, new RepeatButton { Theme = ScrollPage }),
                    }
                    .Bound(Track.MinimumProperty, RangeBase.MinimumProperty)
                    .Bound(Track.MaximumProperty, RangeBase.MaximumProperty)
                    .Bound(Track.ValueProperty, RangeBase.ValueProperty, BindingMode.TwoWay)
                    .Bound(Track.ViewportSizeProperty, Avalonia.Controls.Primitives.ScrollBar.ViewportSizeProperty)
                    .Bound(Track.OrientationProperty, Avalonia.Controls.Primitives.ScrollBar.OrientationProperty)
                    .Bound(Track.DeferThumbDragProperty, Avalonia.Controls.ScrollViewer.IsDeferredScrollingEnabledProperty)
                    .Bound(Track.IsDirectionReversedProperty, Avalonia.Controls.Primitives.ScrollBar.OrientationProperty, converter: s_isVertical),
                }))),
        },
    };

    // The thumb of a scroll bar: a rounded surface, whose color the bar sets for its state.
    private static ControlTheme ScrollThumb { get; } = new(typeof(Thumb))
    {
        Setters =
        {
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<Thumb>((_, _) => new Border()
                .Bound(Border.BackgroundProperty, TemplatedControl.BackgroundProperty)
                .Bound(Border.CornerRadiusProperty, TemplatedControl.CornerRadiusProperty))),
        },
    };

    // An area of the track that scrolls by a page when pressed: invisible, but transparent rather than empty, so that it
    // receives the pointer.
    private static ControlTheme ScrollPage { get; } = new(typeof(RepeatButton))
    {
        Setters =
        {
            new Setter(InputElement.FocusableProperty, false),
            new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<RepeatButton>((_, _) => new Border()
                .Bound(Border.BackgroundProperty, TemplatedControl.BackgroundProperty))),
        },
    };

    // The content of a scroll viewer, which spans the cells of the bars while they hide and float over it.
    private static ScrollContentPresenter ScrollContent(INameScope scope)
    {
        ScrollContentPresenter presenter = Named(scope, ContentPresenterPart, new ScrollContentPresenter())
            .Bound(ContentPresenter.BackgroundProperty, TemplatedControl.BackgroundProperty)
            .Bound(ContentPresenter.PaddingProperty, TemplatedControl.PaddingProperty)
            .Bound(ScrollContentPresenter.HorizontalSnapPointsTypeProperty, Avalonia.Controls.ScrollViewer.HorizontalSnapPointsTypeProperty)
            .Bound(ScrollContentPresenter.VerticalSnapPointsTypeProperty, Avalonia.Controls.ScrollViewer.VerticalSnapPointsTypeProperty)
            .Bound(ScrollContentPresenter.HorizontalSnapPointsAlignmentProperty, Avalonia.Controls.ScrollViewer.HorizontalSnapPointsAlignmentProperty)
            .Bound(ScrollContentPresenter.VerticalSnapPointsAlignmentProperty, Avalonia.Controls.ScrollViewer.VerticalSnapPointsAlignmentProperty)
            .Bound(Avalonia.Controls.ScrollViewer.IsScrollInertiaEnabledProperty, Avalonia.Controls.ScrollViewer.IsScrollInertiaEnabledProperty)
            .Bound(Grid.RowSpanProperty, Avalonia.Controls.ScrollViewer.AllowAutoHideProperty, converter: s_spanUnderBars)
            .Bound(Grid.ColumnSpanProperty, Avalonia.Controls.ScrollViewer.AllowAutoHideProperty, converter: s_spanUnderBars);

        // Touch and pen scroll through a gesture that follows the presenter, as in the templates of Avalonia.
        presenter.GestureRecognizers.Add(new ScrollGestureRecognizer
        {
            [!ScrollGestureRecognizer.CanHorizontallyScrollProperty] = presenter[!ScrollContentPresenter.CanHorizontallyScrollProperty],
            [!ScrollGestureRecognizer.CanVerticallyScrollProperty] = presenter[!ScrollContentPresenter.CanVerticallyScrollProperty],
            [!ScrollGestureRecognizer.IsScrollInertiaEnabledProperty] = presenter[!Avalonia.Controls.ScrollViewer.IsScrollInertiaEnabledProperty],
            [!ScrollGestureRecognizer.OffsetProperty] = presenter[!ScrollContentPresenter.OffsetProperty],
            [!ScrollGestureRecognizer.ViewportProperty] = presenter[!ScrollContentPresenter.ViewportProperty],
            [!ScrollGestureRecognizer.ExtentProperty] = presenter[!ScrollContentPresenter.ExtentProperty],
        });
        return presenter;
    }

    // Places a template part in a cell of a grid.
    private static T InCell<T>(this T part, int row, int column)
        where T : Control
    {
        Grid.SetRow(part, row);
        Grid.SetColumn(part, column);
        return part;
    }

    // The editing area of a field: the text (bound to the field) and the placeholder, scrolling without scroll bars.
    private static Avalonia.Controls.ScrollViewer EditingArea(INameScope scope) => Named(scope, ScrollViewerPart, new Avalonia.Controls.ScrollViewer
    {
        Theme = ScrollViewer,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        Content = new Panel
        {
            Children =
            {
                Named(scope, MartletTextBox.PlaceholderPart, new TextBlock { VerticalAlignment = VerticalAlignment.Center }
                    .Bound(TextBlock.TextProperty, Avalonia.Controls.TextBox.PlaceholderTextProperty)
                    .Bound(TextBlock.ForegroundProperty, Avalonia.Controls.TextBox.PlaceholderForegroundProperty)),
                Named(scope, TextPresenterPart, new TextPresenter { VerticalAlignment = VerticalAlignment.Center }
                    .Bound(TextPresenter.TextProperty, Avalonia.Controls.TextBox.TextProperty, BindingMode.TwoWay)
                    .Bound(TextPresenter.CaretIndexProperty, Avalonia.Controls.TextBox.CaretIndexProperty)
                    .Bound(TextPresenter.SelectionStartProperty, Avalonia.Controls.TextBox.SelectionStartProperty)
                    .Bound(TextPresenter.SelectionEndProperty, Avalonia.Controls.TextBox.SelectionEndProperty)
                    .Bound(TextPresenter.CaretBrushProperty, Avalonia.Controls.TextBox.CaretBrushProperty)
                    .Bound(TextPresenter.CaretBlinkIntervalProperty, Avalonia.Controls.TextBox.CaretBlinkIntervalProperty)
                    .Bound(TextPresenter.SelectionBrushProperty, Avalonia.Controls.TextBox.SelectionBrushProperty)
                    .Bound(TextPresenter.SelectionForegroundBrushProperty, Avalonia.Controls.TextBox.SelectionForegroundBrushProperty)
                    .Bound(TextPresenter.PasswordCharProperty, Avalonia.Controls.TextBox.PasswordCharProperty)
                    .Bound(TextPresenter.RevealPasswordProperty, Avalonia.Controls.TextBox.RevealPasswordProperty)
                    .Bound(TextPresenter.TextAlignmentProperty, Avalonia.Controls.TextBox.TextAlignmentProperty)
                    .Bound(TextPresenter.TextWrappingProperty, Avalonia.Controls.TextBox.TextWrappingProperty)
                    .Bound(TextPresenter.LineHeightProperty, Avalonia.Controls.TextBox.LineHeightProperty)
                    .Bound(TextPresenter.LetterSpacingProperty, Avalonia.Controls.TextBox.LetterSpacingProperty)),
            },
        },
    });

    // Binds a property of a template part to a property of the control that owns the template.
    private static T Bound<T>(
        this T part,
        AvaloniaProperty property,
        AvaloniaProperty source,
        BindingMode mode = BindingMode.OneWay,
        IValueConverter? converter = null)
        where T : Control
    {
        part.Bind(property, new TemplateBinding(source) { Mode = mode, Converter = converter });
        return part;
    }

    // Registers a named template part, which the control finds by its name.
    private static T Named<T>(INameScope scope, string name, T part)
        where T : Control
    {
        part.Name = name;
        scope.Register(name, part);
        return part;
    }
}
