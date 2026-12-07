// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;

namespace MartletUI.Views;

/// <summary>
/// Represents the zoom of the window that a view declares with <c>.Zoom(…)</c>: a fixed value, or a binding that the
/// zoom shortcuts write.
/// </summary>
/// <remarks>
/// Only the root view zooms the window; the host reads the value after each update and clamps it.
/// </remarks>
internal sealed record ZoomSetting
{
    private ZoomSetting(double value, Binding<double>? binding)
    {
        FixedValue = value;
        Binding = binding;
    }

    /// <summary>
    /// Gets the binding that the zoom shortcuts write, or <see langword="null"/> for a fixed zoom.
    /// </summary>
    public Binding<double>? Binding { get; }

    /// <summary>
    /// Gets the declared zoom, read from the binding if there is one; 1 is 100 %.
    /// </summary>
    public double Value => Binding?.Value ?? FixedValue;

    // The zoom when there is no binding.
    private double FixedValue { get; }

    /// <summary>
    /// Returns a zoom that the shortcuts do not change.
    /// </summary>
    /// <param name="value">The zoom; 1 is 100 %.</param>
    /// <returns>The setting.</returns>
    public static ZoomSetting Fixed(double value) => new(value, null);

    /// <summary>
    /// Returns a zoom bound to a state, which the shortcuts write.
    /// </summary>
    /// <param name="binding">The binding of the zoom.</param>
    /// <returns>The setting.</returns>
    public static ZoomSetting Bound(Binding<double> binding) => new(0, binding);
}
