// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MartletUI.State;
using MartletUI.Views;

namespace MartletUI.Widgets;

/// <summary>
/// Keeps the scroll position that a list or a scroll view binds (<c>.ScrollPosition(Bind.FirstVisible)</c>) and its
/// scrolling in step: scrolling writes the key of the row at the anchor, and a new key scrolls to its row.
/// </summary>
/// <remarks>
/// <para>
/// The binding is read in a scope of its own, as the drawing of a canvas: a change of the state scrolls without computing
/// again the view that declares the list. The position moves the nearest scroll view that scrolls on the axis: a list in
/// a scroll view scrolls the scroll view.
/// </para>
/// <para>
/// A new key scrolls once the update that set it has applied the rows: before the next frame when the key comes from an
/// update, after the updates already queued otherwise. The key at the anchor is read after each layout and written once
/// per row, not once per pixel; it is not written while a scroll is pending, which would replace the key it goes to, nor
/// while the control is hidden, which has no row in view.
/// </para>
/// </remarks>
internal sealed class ScrollPositionTracker
{
    // The name of the scope that reads the binding, which has no place in the tree of scopes.
    private const string ReadScopeId = "scroll-position";

    // The rounding of the layout, in pixels: a scroll view scrolls when its content exceeds its viewport by more, and a
    // row is in view when more of it shows.
    private const double LayoutTolerance = 0.5;

    private readonly Control _owner;
    private readonly Func<ScrollViewer?> _ownViewer;
    private readonly Scope _reads;
    private ScrollPositionBinding _binding;
    private IScrollTargets _targets;
    private Primitives.Axis _axis;
    private Action<Action?> _run;
    private object? _known;
    private bool _hasKnown;
    private bool _scrollPending;
    private bool _scrollPosted;
    private bool _writePosted;
    private int _readPending;
    private bool _attached;
    private bool _released;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScrollPositionTracker"/> class.
    /// </summary>
    /// <param name="owner">The control of the list or the scroll view.</param>
    /// <param name="ownViewer">The function that returns the scroll viewer of the control.</param>
    /// <param name="binding">The scroll position that the view binds.</param>
    /// <param name="axis">The axis of scrolling.</param>
    /// <param name="targets">The rows that the position names.</param>
    /// <param name="run">The function that runs an action of the view, then updates the interface.</param>
    public ScrollPositionTracker(
        Control owner,
        Func<ScrollViewer?> ownViewer,
        ScrollPositionBinding binding,
        Primitives.Axis axis,
        IScrollTargets targets,
        Action<Action?> run)
    {
        _owner = owner;
        _ownViewer = ownViewer;
        _binding = binding;
        _axis = axis;
        _targets = targets;
        _run = run;
        _reads = new Scope(RequestRead, ReadScopeId, identity: null);
        _attached = owner.IsAttachedToVisualTree();
        owner.AttachedToVisualTree += OnAttachedToVisualTree;
        owner.DetachedFromVisualTree += OnDetachedFromVisualTree;
        owner.LayoutUpdated += OnLayoutUpdated;
        if (_attached)
        {
            Read(DispatcherPriority.Normal);
        }
    }

    /// <summary>
    /// Applies the scroll position of the current view, after an update that may have changed the rows.
    /// </summary>
    /// <param name="binding">The scroll position that the view binds.</param>
    /// <param name="axis">The axis of scrolling.</param>
    /// <param name="targets">The rows that the position names.</param>
    /// <param name="run">The function that runs an action of the view, then updates the interface.</param>
    public void Apply(ScrollPositionBinding binding, Primitives.Axis axis, IScrollTargets targets, Action<Action?> run)
    {
        _binding = binding;
        _axis = axis;
        _targets = targets;
        _run = run;
        if (_attached)
        {
            // The update runs before the next frame, with the rows in place: a new key scrolls before that frame.
            Read(DispatcherPriority.Normal);
        }
    }

    /// <summary>
    /// Stops following the scrolling: the scope of the binding no longer reads its state.
    /// </summary>
    public void Release()
    {
        if (_released)
        {
            return;
        }

        _released = true;
        _owner.AttachedToVisualTree -= OnAttachedToVisualTree;
        _owner.DetachedFromVisualTree -= OnDetachedFromVisualTree;
        _owner.LayoutUpdated -= OnLayoutUpdated;
        _reads.Release();
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _attached = true;

        // A control that gains or loses a decoration is detached, then attached again, without an update: the reads
        // released on detach are taken again, and a scroll that waited goes on.
        Read(DispatcherPriority.Normal);
        if (_scrollPending)
        {
            PostScroll(DispatcherPriority.Normal);
        }
    }

    // Detached (the window closed, or the view left): the state no longer keeps the control in memory.
    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _reads.Release();
    }

    // Reads the key that the binding holds, while its scope records the state it reads; a new key scrolls to its row.
    private void Read(DispatcherPriority priority)
    {
        object? key = null;
        _reads.Evaluate(() => key = _binding.Key);
        if (_hasKnown && Equals(key, _known))
        {
            return;
        }

        _known = key;
        _hasKnown = true;
        _scrollPending = key is not null;
        if (_scrollPending)
        {
            PostScroll(priority);
        }
    }

    // The state that the binding reads changed, on any thread: read it again once, on the user interface thread, after
    // the updates already queued, which apply the rows that the new key may name.
    private void RequestRead()
    {
        if (Interlocked.Exchange(ref _readPending, 1) == 1)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            Interlocked.Exchange(ref _readPending, 0);

            // Detached in the meantime: reading would subscribe the scope again, and the state would keep the control.
            if (!_released && _attached)
            {
                Read(DispatcherPriority.Default);
            }
        });
    }

    private void PostScroll(DispatcherPriority priority)
    {
        if (_scrollPosted)
        {
            return;
        }

        _scrollPosted = true;
        Dispatcher.UIThread.Post(Scroll, priority);
    }

    // Scrolls the row of the known key to the anchor; a list builds the row first if it is out of view.
    private void Scroll()
    {
        if (_released || !_attached || !_owner.IsEffectivelyVisible || !_scrollPending || _known is not { } key)
        {
            // Hidden: the layout that shows the control posts the scroll again.
            _scrollPosted = false;
            return;
        }

        // The rows that the update applied are laid out first; meanwhile, the scroll stays marked as posted, since the
        // layout would post it again.
        _owner.UpdateLayout();
        _scrollPosted = false;
        _scrollPending = false;
        if (_targets.Find(key) is not { } target || Viewer() is not { } viewer)
        {
            // No row has the key: the binding goes back to the row at the anchor.
            PostWrite();
            return;
        }

        viewer.Offset = WithLength(viewer.Offset, OffsetFor(target, viewer));
    }

    // After a layout: a scroll that waited for it goes on; otherwise, the key of the row at the anchor is written if it
    // changed.
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (_scrollPending)
        {
            PostScroll(DispatcherPriority.Normal);
        }
        else if (_hasKnown && !Equals(_binding.ValueOf(KeyAtAnchor()), _known))
        {
            PostWrite();
        }
    }

    // Writing the state updates the interface: not in the middle of a layout or a scroll.
    private void PostWrite()
    {
        if (_writePosted)
        {
            return;
        }

        _writePosted = true;
        Dispatcher.UIThread.Post(Write);
    }

    // Writes the key of the row at the anchor, unless a key was set since the last read: that key wins, and its read is
    // queued. A hidden control has no row in view: the binding keeps its key until the control shows again.
    private void Write()
    {
        _writePosted = false;
        if (_released || !_attached || !_owner.IsEffectivelyVisible || _scrollPending || !Equals(_binding.Key, _known))
        {
            return;
        }

        object? key = KeyAtAnchor();
        object? value = _binding.ValueOf(key);
        if (Equals(value, _known))
        {
            return;
        }

        _known = value;
        ScrollPositionBinding binding = _binding;
        _run(() => binding.Write(key));
    }

    // The key of the row at the anchor: the first row in view, the row at the center (or the first one after it), or the
    // last row in view. Only the rows whose key the binding can hold are counted.
    private object? KeyAtAnchor()
    {
        if (Viewer() is not { } viewer)
        {
            return null;
        }

        double start = Length(viewer.Offset);
        double end = start + Length(viewer.Viewport);
        double center = (start + end) / 2;
        object? found = null;
        foreach (ScrollTarget target in _targets.Built)
        {
            if (!_binding.Accepts(target.Key) || SpanOf(target, viewer) is not { } span || span.End <= start + LayoutTolerance)
            {
                continue;
            }

            if (span.Start >= end - LayoutTolerance)
            {
                break;
            }

            if (_binding.Anchor == Primitives.Align.Start || (_binding.Anchor == Primitives.Align.Center && span.End > center))
            {
                return target.Key;
            }

            found = target.Key;
        }

        return found;
    }

    // The offset that puts a row at the anchor, as far as the content allows.
    private double OffsetFor(ScrollTarget target, ScrollViewer viewer)
    {
        double viewport = Length(viewer.Viewport);
        double offset = SpanOf(target, viewer) is not { } span ? Length(viewer.Offset) : _binding.Anchor switch
        {
            Primitives.Align.Center => span.Start + ((span.End - span.Start - viewport) / 2),
            Primitives.Align.End => span.End - viewport,
            _ => span.Start,
        };
        return Math.Clamp(offset, 0, Math.Max(0, Length(viewer.Extent) - viewport));
    }

    // Where the visible controls of a row lie in the content of a scroll viewer, along the axis.
    private (double Start, double End)? SpanOf(ScrollTarget target, ScrollViewer viewer)
    {
        if (viewer.Presenter?.Child is not { } content)
        {
            return null;
        }

        (double Start, double End)? span = null;
        foreach (Control control in target.Controls)
        {
            if (!control.IsEffectivelyVisible || control.TransformToVisual(content) is not { } transform)
            {
                continue;
            }

            Rect bounds = new Rect(control.Bounds.Size).TransformToAABB(transform);
            (double start, double end) = _axis == Primitives.Axis.Vertical ? (bounds.Top, bounds.Bottom) : (bounds.Left, bounds.Right);
            span = span is { } union ? (Math.Min(union.Start, start), Math.Max(union.End, end)) : (start, end);
        }

        return span;
    }

    // The nearest scroll viewer that scrolls on the axis: that of the control, or one that holds it (a list in a scroll
    // view). When none scrolls, that of the control, whose offset stays at zero.
    private ScrollViewer? Viewer()
    {
        ScrollViewer? own = _ownViewer();
        if (own is not null && Scrolls(own))
        {
            return own;
        }

        return _owner.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault(Scrolls) ?? own;
    }

    private bool Scrolls(ScrollViewer viewer) => Length(viewer.Extent) - Length(viewer.Viewport) > LayoutTolerance;

    private double Length(Size size) => _axis == Primitives.Axis.Vertical ? size.Height : size.Width;

    private double Length(Vector vector) => _axis == Primitives.Axis.Vertical ? vector.Y : vector.X;

    private Vector WithLength(Vector vector, double length) => _axis == Primitives.Axis.Vertical ? vector.WithY(length) : vector.WithX(length);
}
