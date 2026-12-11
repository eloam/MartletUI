// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using MartletUI.Views;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the control of <c>ScrollView</c>: a scroll viewer along one axis, with the scroll bars of the theme.
/// </summary>
/// <remarks>
/// The content keeps its natural length on the axis of scrolling, at the start of the viewport, as in SwiftUI: content
/// shorter than the viewport is not stretched, so a <c>Spacer()</c> in it takes no space. On the other axis, the
/// content fills the viewport.
/// </remarks>
[TemplatePart(HorizontalScrollBarPart, typeof(MartletScrollBar))]
[TemplatePart(VerticalScrollBarPart, typeof(MartletScrollBar))]
internal sealed class MartletScrollView : ScrollViewer
{
    /// <summary>
    /// The name of the horizontal scroll bar in the template, which the scroll viewer looks up.
    /// </summary>
    public const string HorizontalScrollBarPart = "PART_HorizontalScrollBar";

    /// <summary>
    /// The name of the vertical scroll bar in the template, which the scroll viewer looks up.
    /// </summary>
    public const string VerticalScrollBarPart = "PART_VerticalScrollBar";

    private MartletScrollBar? _horizontalBar;
    private MartletScrollBar? _verticalBar;
    private ScrollPositionTracker? _position;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartletScrollView"/> class.
    /// </summary>
    public MartletScrollView()
    {
        Theme = MartletThemes.ScrollViewer;
        ApplyAxis();
    }

    /// <summary>
    /// Gets or sets the axis along which the content scrolls.
    /// </summary>
    public Primitives.Axis Axis
    {
        get;
        set
        {
            field = value;
            ApplyAxis();
        }
    } = Primitives.Axis.Vertical;

    /// <summary>
    /// Gets or sets the look of the scroll bars.
    /// </summary>
    public ScrollBarLook? BarLook
    {
        get;
        set
        {
            field = value;
            ApplyBarLook();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the content fills the view when it is shorter, instead of keeping its
    /// length at the start of the view.
    /// </summary>
    /// <remarks>
    /// The panel of a list needs it: Avalonia limits the rows it builds to the bounds of the panel, and does not tell
    /// it that they grew. In a panel as long as its rows, the rows added to a short list were never built. Covered by
    /// <c>ListTests.A_short_list_that_grows_fills_the_view</c>.
    /// </remarks>
    public bool ContentFills
    {
        get;
        set
        {
            field = value;
            AlignContent();
        }
    }

    private bool Vertical => Axis == Primitives.Axis.Vertical;

    /// <summary>
    /// Shows a control as the content that scrolls.
    /// </summary>
    /// <param name="content">The control of the content.</param>
    public void Show(Control content)
    {
        if (!ReferenceEquals(Content, content))
        {
            Content = content;
        }

        AlignContent();
    }

    /// <summary>
    /// Binds the scroll position of the scroll view to the key of the child at an anchor, or removes the binding.
    /// </summary>
    /// <param name="binding">The scroll position that the view binds, or <see langword="null"/>.</param>
    /// <param name="targets">The children that the position names.</param>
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
            _position = new ScrollPositionTracker(this, () => this, binding, Axis, targets, run);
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
        _horizontalBar = e.NameScope.Find<MartletScrollBar>(HorizontalScrollBarPart);
        _verticalBar = e.NameScope.Find<MartletScrollBar>(VerticalScrollBarPart);
        ApplyBarLook();
    }

    private void ApplyAxis()
    {
        HorizontalScrollBarVisibility = Vertical ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        VerticalScrollBarVisibility = Vertical ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        AlignContent();
    }

    private void AlignContent()
    {
        if (Content is Control content)
        {
            content.HorizontalAlignment =
                Vertical || ContentFills ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
            content.VerticalAlignment = Vertical && !ContentFills ? VerticalAlignment.Top : VerticalAlignment.Stretch;
        }
    }

    private void ApplyBarLook()
    {
        if (_horizontalBar is not null)
        {
            _horizontalBar.Look = BarLook;
        }

        if (_verticalBar is not null)
        {
            _verticalBar.Look = BarLook;
        }
    }
}
