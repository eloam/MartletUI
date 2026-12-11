// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.Theming;
using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays a <c>Divider()</c> with a solid line, with the thickness and color of the theme
/// (<see cref="DividerTheme"/>); <c>.Height(…)</c> and <c>.Background(…)</c> replace them.
/// </summary>
/// <remarks>
/// <c>.Border(…)</c> and <c>.Radius(…)</c> apply to the line, and <c>.Padding(…)</c> keeps a space around it.
/// </remarks>
internal sealed class DividerAdapter : ViewAdapter<DividerView, Border>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly DividerAdapter Instance = new();

    /// <summary>
    /// Returns a value indicating that the line draws its own background, which is its color: no wrapper is needed.
    /// </summary>
    /// <param name="view">The view of the line.</param>
    /// <param name="theme">The theme of the line.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    public override bool DrawsDecoration(View view, Theme theme) => true;

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, Border line, DividerView view, ViewEnvironment environment)
    {
        Theme theme = environment.Theme;
        line.SetBrush(Border.BackgroundProperty, theme[view.Background ?? theme.Divider.Color]);
        Decorations.PaintFrame(line, view, theme);
        line.Margin = (view.Padding ?? default).ToAvalonia();

        // The natural height is the thickness of the theme, between the borders of the line, unless the view sets a
        // height (applied with its size).
        line.MinHeight = view.Height is null
            ? theme.Divider.Thickness + line.BorderThickness.Top + line.BorderThickness.Bottom
            : 0;
    }
}
