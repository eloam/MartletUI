// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays a <c>Toolbar</c> with a <see cref="Surface"/> that fills the width, in the look of the theme
/// (<see cref="ToolbarTheme"/>) that the modifiers of the view replace, around the row of its views; or the view of the
/// template (<c>.Template(…)</c> or the theme's).
/// </summary>
internal sealed class ToolbarAdapter : ViewAdapter<ToolbarView, Surface>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly ToolbarAdapter Instance = new();

    /// <inheritdoc/>
    public override bool DrawsDecoration => true;

    /// <inheritdoc/>
    protected override void Attach(Reconciler reconciler, Node node, Surface bar) =>
        bar.TapAction = () => reconciler.Run(node.View.TapAction, node);

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, Surface bar, ToolbarView view, ViewEnvironment environment)
    {
        Theme theme = environment.Theme;
        View? template = ControlTemplates.Build(view, theme, hovered: false, pressed: false, focused: false);
        bar.Child = reconciler.RenderTemplate(node, template ?? view.StateIn(theme).Content);
        if (template is null)
        {
            PaintStandardLook(bar, view, theme);
        }
        else
        {
            // The template draws the bar and gives it its size; the surface only keeps the click.
            View bare = view with { Background = null, BorderColor = null, CornerRadius = null, Padding = null };
            Decorations.Paint(bar, bare, theme);
            bar.MinHeight = 0;
        }
    }

    /// <summary>
    /// Returns the flexibility of the bar: it takes the whole width.
    /// </summary>
    /// <param name="node">The node of the bar.</param>
    /// <param name="view">The view of the bar.</param>
    /// <returns>Whether the bar fills the available width and height.</returns>
    protected override (bool Width, bool Height) FlexOf(Node node, ToolbarView view) =>
        (true, node.Template is { FillHeight: true });

    private static void PaintStandardLook(Surface bar, ToolbarView view, Theme theme)
    {
        ToolbarTheme look = theme.Toolbar;
        ToolbarVariant variant = ControlTemplates.VariantOf(view, theme);
        ToolbarView dressed = view with
        {
            Background = view.Background ?? variant.Background,
            BorderColor = view.BorderColor ?? variant.BorderColor,
            CornerRadius = view.CornerRadius ?? look.Radius,
            Padding = view.Padding ?? look.Padding,
        };
        Decorations.Paint(bar, dressed, theme);
        if (dressed.BorderColor is not null && view.BorderWidth is null)
        {
            bar.BorderThickness = look.BorderWidth.ToAvalonia();
        }

        bar.MinHeight = view.Height is null ? look.Height : 0;
    }
}
