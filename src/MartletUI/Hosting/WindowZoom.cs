// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Media;
using MartletUI.Primitives;
using MartletUI.State;
using MartletUI.Views;

namespace MartletUI.Hosting;

/// <summary>
/// Applies the zoom of the interface to a window: the zoom that the root view declares (<c>.Zoom(Bind.Zoom)</c>), or
/// the window's own, which Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) change.
/// </summary>
/// <remarks>
/// <para>
/// A bound zoom is read in a scope of its own, as the drawing of a canvas: a change of its state zooms the window without
/// computing again the view that declares it. The shortcuts write the binding; a fixed zoom ignores them.
/// </para>
/// <para>
/// A value outside the bounds zooms to the nearest one, which is written back to the bound state, so that the state
/// shows what the window shows. It is written back once per value read: a setter that refuses the bound does not loop.
/// </para>
/// </remarks>
/// <param name="transform">The control that scales the content of the window.</param>
/// <param name="requestUpdate">The action that schedules an update of the window, when the bound state changes.</param>
internal sealed class WindowZoom(LayoutTransformControl transform, Action requestUpdate)
{
    /// <summary>
    /// The smallest zoom (50 %).
    /// </summary>
    internal const double Min = 0.5;

    /// <summary>
    /// The largest zoom (300 %).
    /// </summary>
    internal const double Max = 3;

    /// <summary>
    /// The step of the zoom shortcuts (10 %).
    /// </summary>
    internal const double Step = 0.1;

    /// <summary>
    /// The actual size (100 %): the zoom that Ctrl 0 restores, that of a window without <c>.Zoom</c>, and that of a value
    /// that is not a number.
    /// </summary>
    internal const double ActualSize = 1;

    // The digits that a step keeps: 1.1, 1.2…, rather than 1.2000000000000002.
    private const int StepDigits = 1;

    // The name of the scope that reads the binding, which has no place in the tree of scopes.
    private const string ReadScopeId = "zoom";

    private static readonly Primitives.KeyGesture[] s_zoomInGestures =
    [
        new(KeyCode.Plus, Primitives.KeyModifiers.Ctrl),
        new(KeyCode.Equal, Primitives.KeyModifiers.Ctrl),
    ];

    private static readonly Primitives.KeyGesture s_zoomOutGesture = new(KeyCode.Minus, Primitives.KeyModifiers.Ctrl);
    private static readonly Primitives.KeyGesture s_actualSizeGesture = new(KeyCode.D0, Primitives.KeyModifiers.Ctrl);

    private readonly LayoutTransformControl _transform = transform;
    private readonly Scope _reads = new(requestUpdate, ReadScopeId, identity: null);
    private ZoomSetting? _declared;
    private double _own = ActualSize;
    private double? _refused;

    /// <summary>
    /// Gets the zoom applied to the window, from <see cref="Min"/> to <see cref="Max"/>; 1 is 100 %.
    /// </summary>
    public double Value { get; private set; } = ActualSize;

    /// <summary>
    /// Gets or sets a value indicating whether Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) change the zoom.
    /// </summary>
    public bool ShortcutsEnabled { get; set; } = true;

    /// <summary>
    /// Applies the zoom that the root view declares, after an update.
    /// </summary>
    /// <param name="declared">The zoom of the root view, or <see langword="null"/> for the window's own.</param>
    /// <returns><see langword="true"/> if a value outside the bounds was written back to its state, so that the views
    /// that show it must be updated again; otherwise, <see langword="false"/>.</returns>
    public bool Apply(ZoomSetting? declared)
    {
        _declared = declared;
        double value = _own;
        if (declared is not null)
        {
            _reads.Evaluate(() => value = declared.Value);
        }
        else
        {
            _reads.Release();
        }

        double zoom = double.IsNaN(value) ? ActualSize : Math.Clamp(value, Min, Max);
        Show(zoom);
        if (zoom.Equals(value))
        {
            _refused = null;
            return false;
        }

        if (declared?.Binding is not { } binding || value.Equals(_refused))
        {
            return false;
        }

        _refused = value;
        binding.Set(zoom);
        return true;
    }

    /// <summary>
    /// Zooms in, zooms out or restores the actual size, if a key is a zoom shortcut and the zoom can change.
    /// </summary>
    /// <param name="key">The pressed key.</param>
    /// <param name="modifiers">The modifier keys held.</param>
    /// <param name="run">The function that runs an action of the application, then updates the window: it writes a bound
    /// zoom.</param>
    /// <returns><see langword="true"/> if the key changed the zoom; otherwise, <see langword="false"/>.</returns>
    public bool Shortcut(KeyCode key, Primitives.KeyModifiers modifiers, Action<Action?> run)
    {
        if (!ShortcutsEnabled || Target(key, modifiers) is not { } zoom)
        {
            return false;
        }

        switch (_declared)
        {
            case null:
                _own = zoom;
                Show(zoom);
                return true;
            case { Binding: { } binding }:
                run(() => binding.Set(zoom));
                return true;
            default:
                // A fixed zoom: there is nothing to write.
                return false;
        }
    }

    /// <summary>
    /// Stops reading the bound state, when the window closes: the state no longer keeps the window in memory.
    /// </summary>
    public void Release() => _reads.Release();

    // The zoom that a shortcut goes to, from the zoom that the window shows, or null if the key is not a zoom shortcut.
    private double? Target(KeyCode key, Primitives.KeyModifiers modifiers)
    {
        if (s_zoomInGestures.Any(g => g.Matches(key, modifiers)))
        {
            return Math.Min(Math.Round(Value + Step, StepDigits), Max);
        }

        if (s_zoomOutGesture.Matches(key, modifiers))
        {
            return Math.Max(Math.Round(Value - Step, StepDigits), Min);
        }

        return s_actualSizeGesture.Matches(key, modifiers) ? ActualSize : null;
    }

    private void Show(double zoom)
    {
        if (zoom == Value)
        {
            return;
        }

        Value = zoom;
        _transform.LayoutTransform = zoom == ActualSize ? null : new ScaleTransform(zoom, zoom);
    }
}
