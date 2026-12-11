// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays an <c>Icon</c> with an <see cref="IconGlyph"/>, in the color of the text around it and in proportion to its
/// size (<see cref="IconTheme.Scale"/>).
/// </summary>
internal sealed class IconAdapter : ViewAdapter<IconView, IconGlyph>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly IconAdapter Instance = new();

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, IconGlyph icon, IconView view, ViewEnvironment environment) =>
        icon.Show(
            view.Drawing,
            MathF.Round(environment.FontFor(view).Size * environment.Theme.Icon.Scale),
            environment.ForegroundFor(view));
}
