// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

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
            content.HorizontalAlignment = Vertical ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
            content.VerticalAlignment = Vertical ? VerticalAlignment.Top : VerticalAlignment.Stretch;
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
