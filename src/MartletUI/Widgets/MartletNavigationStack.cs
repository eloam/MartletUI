// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using MartletUI.Reconciliation;
using MartletUI.Views;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the control of a navigation stack: a bar at the top, then one container per screen, all of them kept, the
/// one on top visible.
/// </summary>
/// <remarks>
/// Each screen fills the stack below the bar, as the root view fills the window. A covered screen is hidden, so it is
/// neither measured nor drawn, and keeps its controls (scroll position, caret, selection); its focus is remembered and
/// given back when it is on top again.
/// </remarks>
internal sealed class MartletNavigationStack : Panel
{
    private readonly Dictionary<string, ScreenHost> _hosts = [];
    private ScreenHost? _top;
    private Control? _bar;

    /// <summary>
    /// Gets or sets the action that goes back, or <see langword="null"/> when the stack shows its root.
    /// </summary>
    /// <remarks>
    /// The host runs it for the back keys and the back button of the mouse, in the innermost visible stack that has one.
    /// </remarks>
    public Action? Back { get; set; }

    /// <summary>
    /// Gets or sets the handle of the stack, which the host gives to an action declared outside any stack.
    /// </summary>
    public NavigationHandle? Handle { get; set; }

    /// <summary>
    /// Shows the screens of the stack, from the bottom to the top, below a bar; the screens that are not in the list are
    /// removed.
    /// </summary>
    /// <param name="screens">The place of each screen in the stack, which identifies its container, and its control.</param>
    /// <param name="bar">The control of the bar, or <see langword="null"/> for none.</param>
    public void Show(IReadOnlyList<(string Place, Control Content)> screens, Control? bar)
    {
        var controls = new List<Control>(screens.Count + 1);
        if (bar is not null)
        {
            controls.Add(bar);
        }

        var places = new HashSet<string>(screens.Count);
        foreach ((string place, Control content) in screens)
        {
            places.Add(place);
            if (!_hosts.TryGetValue(place, out ScreenHost? host))
            {
                host = new ScreenHost();
                _hosts[place] = host;
            }

            if (!ReferenceEquals(host.Child, content))
            {
                ControlTree.Detach(content);
                host.Child = content;
            }

            controls.Add(host);
        }

        ScreenHost? top = screens.Count > 0 ? (ScreenHost)controls[^1] : null;
        if (!ReferenceEquals(top, _top))
        {
            // Before the screen that was on top is hidden or removed: the focus is gone afterwards.
            _top?.RememberFocus();
        }

        foreach (string place in _hosts.Keys.Where(place => !places.Contains(place)).ToList())
        {
            _hosts[place].Child = null;
            _hosts.Remove(place);
        }

        _bar = bar;
        ControlTree.Arrange(Children, controls);
        foreach (ScreenHost host in _hosts.Values)
        {
            host.IsVisible = ReferenceEquals(host, top);
        }

        if (!ReferenceEquals(top, _top))
        {
            top?.RestoreFocus();
            _top = top;
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double barHeight = 0;
        double width = 0;
        if (_bar is not null)
        {
            _bar.Measure(availableSize);
            barHeight = _bar.DesiredSize.Height;
            width = _bar.DesiredSize.Width;
        }

        Size screen = availableSize.WithHeight(Math.Max(0, availableSize.Height - barHeight));
        double height = 0;
        foreach (ScreenHost host in _hosts.Values)
        {
            host.Measure(screen);
            width = Math.Max(width, host.DesiredSize.Width);
            height = Math.Max(height, host.DesiredSize.Height);
        }

        return new Size(width, barHeight + height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double barHeight = _bar is null ? 0 : Math.Min(_bar.DesiredSize.Height, finalSize.Height);
        _bar?.Arrange(new Rect(0, 0, finalSize.Width, barHeight));
        var screen = new Rect(0, barHeight, finalSize.Width, finalSize.Height - barHeight);
        foreach (ScreenHost host in _hosts.Values)
        {
            host.Arrange(screen);
        }

        return finalSize;
    }
}
