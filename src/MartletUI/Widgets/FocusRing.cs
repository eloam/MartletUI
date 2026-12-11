// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using MartletUI.Reconciliation;

namespace MartletUI.Widgets;

/// <summary>
/// Shows which control has the keyboard focus, with a ring around it in the look of its theme.
/// </summary>
/// <remarks>
/// The ring is the focus adorner of the control: Avalonia shows it above the window when the focus comes from the
/// keyboard, so it takes no space and does not move the control. The adapter of the control sets its look.
/// </remarks>
internal sealed class FocusRing : Border
{
    /// <summary>
    /// Defines the look of the ring, set on the control by its adapter and followed by the ring.
    /// </summary>
    public static readonly AttachedProperty<FocusLook?> LookProperty =
        AvaloniaProperty.RegisterAttached<FocusRing, Control, FocusLook?>("Look");

    private IDisposable? _following;

    /// <summary>
    /// Initializes a new instance of the <see cref="FocusRing"/> class.
    /// </summary>
    public FocusRing()
    {
        IsHitTestVisible = false;
    }

    /// <summary>
    /// Sets the look of the ring of a control.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <param name="look">The look of the ring.</param>
    public static void SetLook(Control control, FocusLook look) => control.SetValue(LookProperty, look);

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (AdornerLayer.GetAdornedElement(this) is { } control)
        {
            _following = Bind(LookProperty, control.GetObservable(LookProperty));
        }
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _following?.Dispose();
        _following = null;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LookProperty && change.GetNewValue<FocusLook?>() is { } look)
        {
            Paint(look);
        }
    }

    private void Paint(FocusLook look)
    {
        double outside = look.Gap + look.Thickness;
        this.SetBrush(BorderBrushProperty, look.Color);
        BorderThickness = new Thickness(look.Thickness);
        CornerRadius = new CornerRadius(look.Radius + outside);
        Margin = new Thickness(-outside);
    }
}
