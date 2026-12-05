// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using MartletUI.Reconciliation;

namespace MartletUI.Widgets;

/// <summary>
/// Represents a scroll bar of a scroll view: a thumb on a track, without line buttons, drawn from the theme.
/// </summary>
/// <remarks>
/// The bar keeps its thickness, so that the space it takes and the area that the pointer can rest on do not change.
/// While it hides (<see cref="ScrollBar.AllowAutoHide"/> and not <see cref="ScrollBar.IsExpanded"/>), the thumb is thin,
/// at the outer edge of the bar, and the track is not drawn. The colors of the thumb follow its state: rest, hover, drag.
/// </remarks>
[TemplatePart(BackgroundPart, typeof(Border))]
[TemplatePart(ThumbPart, typeof(Thumb))]
internal sealed class MartletScrollBar : ScrollBar
{
    /// <summary>
    /// The name of the template part that draws the track.
    /// </summary>
    public const string BackgroundPart = "PART_Background";

    /// <summary>
    /// The name of the thumb in the template.
    /// </summary>
    public const string ThumbPart = "PART_Thumb";

    private Border? _background;
    private Thumb? _thumb;
    private bool _isDragging;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartletScrollBar"/> class.
    /// </summary>
    public MartletScrollBar()
    {
        Theme = MartletThemes.ScrollBar;
    }

    /// <summary>
    /// Gets or sets the look of the bar, or <see langword="null"/> for a bar that the theme does not draw (the hidden bars
    /// of a text field).
    /// </summary>
    public ScrollBarLook? Look
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            ApplyLook();
        }
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (_thumb is not null)
        {
            _thumb.PropertyChanged -= OnThumbPropertyChanged;
            _thumb.DragStarted -= OnThumbDragStarted;
            _thumb.DragCompleted -= OnThumbDragCompleted;
        }

        _background = e.NameScope.Find<Border>(BackgroundPart);
        _thumb = e.NameScope.Find<Thumb>(ThumbPart);
        _isDragging = false;
        if (_thumb is not null)
        {
            _thumb.PropertyChanged += OnThumbPropertyChanged;
            _thumb.DragStarted += OnThumbDragStarted;
            _thumb.DragCompleted += OnThumbDragCompleted;
        }

        ApplyLook();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsExpandedProperty || change.Property == AllowAutoHideProperty || change.Property == OrientationProperty)
        {
            ApplyLook();
        }
    }

    private void OnThumbPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsPointerOverProperty)
        {
            ApplyLook();
        }
    }

    private void OnThumbDragStarted(object? sender, VectorEventArgs e)
    {
        _isDragging = true;
        ApplyLook();
    }

    private void OnThumbDragCompleted(object? sender, VectorEventArgs e)
    {
        _isDragging = false;
        ApplyLook();
    }

    private void ApplyLook()
    {
        if (Look is not { } look || _background is null || _thumb is null)
        {
            return;
        }

        bool vertical = Orientation == Orientation.Vertical;
        bool expanded = !AllowAutoHide || IsExpanded;

        Width = vertical ? look.Thickness : double.NaN;
        Height = vertical ? double.NaN : look.Thickness;
        _background.CornerRadius = new CornerRadius(look.Radius);
        _background.SetBrush(Border.BackgroundProperty, expanded ? look.Track : (Primitives.Color?)null);

        // A hiding bar keeps a thin thumb along its outer edge: the right edge of a vertical bar, the bottom of the other.
        double inset = expanded ? 0 : Math.Max(0, look.Thickness - look.CollapsedThickness);
        _thumb.Margin = vertical ? new Thickness(inset, 0, 0, 0) : new Thickness(0, inset, 0, 0);
        _thumb.MinHeight = vertical ? look.MinThumbLength : 0;
        _thumb.MinWidth = vertical ? 0 : look.MinThumbLength;
        _thumb.CornerRadius = new CornerRadius(look.Radius);
        _thumb.SetBrush(
            TemplatedControl.BackgroundProperty,
            _isDragging ? look.ThumbPressed : _thumb.IsPointerOver ? look.ThumbHover : look.Thumb);
    }
}
