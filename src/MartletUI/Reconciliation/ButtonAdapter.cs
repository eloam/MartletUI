// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays a <c>Button</c> view with a <see cref="MartletButton"/>, in the colors of its style (<c>.Style(…)</c>) in
/// the theme, with the overlay of the style under the pointer and while pressed.
/// </summary>
/// <remarks>
/// A button shows its text, or its own view (an icon, an icon and a text…) in the font and color of its style.
/// With a template (<c>.Template(…)</c> or the theme's), the button shows the view of the template, recomputed when its
/// state changes. A click runs the action of the current view.
/// </remarks>
internal sealed class ButtonAdapter : ViewAdapter<ButtonView, MartletButton>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly ButtonAdapter Instance = new();

    /// <summary>
    /// Returns a value indicating whether the button draws the decoration of the view: a template draws its own look,
    /// and the decoration goes around it.
    /// </summary>
    /// <param name="view">The view of the button.</param>
    /// <param name="theme">The theme of the button.</param>
    /// <returns><see langword="true"/> if the button has no template.</returns>
    public override bool DrawsDecoration(View view, Theme theme) =>
        ControlTemplates.TemplateOf((ButtonView)view, theme) is null;

    /// <inheritdoc/>
    protected override void Attach(Reconciler reconciler, Node node, MartletButton button)
    {
        button.Click += (_, _) => reconciler.Run(((ButtonView)node.View).OnClick, node);
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property == InputElement.IsPointerOverProperty || e.Property == Button.IsPressedProperty)
            {
                Paint(reconciler, node, button);
            }
        };
    }

    /// <inheritdoc/>
    protected override void Update(Reconciler reconciler, Node node, MartletButton button, ButtonView view, ViewEnvironment environment)
    {
        button.SetFont(environment.FontFor(view));
        button.VerticalContentAlignment = VerticalAlignment.Center;
        AutomationProperties.SetName(button, view.Label);
        FocusRing.SetLook(
            button, FocusLook.Of(environment.Theme, view.CornerRadius ?? environment.Theme.Button.Radius));
        Paint(reconciler, node, button);

        // The view of the button does not depend on its state: it is applied here only, not under the pointer.
        if (view.Content is { } content && ControlTemplates.TemplateOf(view, environment.Theme) is null)
        {
            ColorValue color = view.Foreground ?? ControlTemplates.VariantOf(view, environment.Theme).Foreground;
            ViewEnvironment inside = environment.ForContentOf(view) with { Foreground = environment.Theme[color] };
            button.Content = reconciler.RenderTemplate(node, content, inside);
        }

        button.HorizontalContentAlignment = Stretches(node, view).Width
            ? HorizontalAlignment.Stretch
            : HorizontalAlignment.Center;
    }

    /// <summary>
    /// Returns the flexibility of a button: that of the view it shows, such as a row with a <c>Spacer()</c>.
    /// </summary>
    /// <param name="node">The node of the button.</param>
    /// <param name="view">The view of the button.</param>
    /// <returns>Whether the button fills the available width and height.</returns>
    protected override (bool Width, bool Height) FlexOf(Node node, ButtonView view) => Stretches(node, view);

    private static (bool Width, bool Height) Stretches(Node node, ButtonView view) =>
        view.Content is not null && node.Template is { } content
            ? (content.FillWidth, content.FillHeight)
            : (false, false);

    // The look for the current state (hover, pressed): the view of the template if there is one, otherwise the colors of
    // the style, with an overlay under the pointer and a stronger one while pressed.
    private static void Paint(Reconciler reconciler, Node node, MartletButton button)
    {
        var view = (ButtonView)node.View;
        Theme theme = node.Environment.Theme;
        ButtonVariant variant = ControlTemplates.VariantOf(view, theme);
        bool hovered = button.IsPointerOver;
        bool pressed = hovered && button.IsPressed;

        if (ControlTemplates.Build(view, theme, hovered, pressed, focused: false) is { } template)
        {
            button.Content = reconciler.RenderTemplate(node, template);
            button.ClearValue(TemplatedControl.BackgroundProperty);
            button.ClearValue(TemplatedControl.ForegroundProperty);
            button.ClearValue(TemplatedControl.BorderBrushProperty);
            button.BorderThickness = default;
            button.CornerRadius = default;

            // The template handles its own spacing; the modifiers of the view go around it (see DrawsDecoration).
            button.Padding = default;
            return;
        }

        ColorValue? border = view.BorderColor ?? variant.BorderColor;
        float overlay = pressed ? variant.PressedOverlay : hovered ? variant.HoverOverlay : 0;
        if (view.Content is null)
        {
            node.Template = null;
            button.Content = view.Label;
        }

        button.SetBrush(TemplatedControl.BackgroundProperty, theme.Overlay(theme[view.Background ?? variant.Background], overlay));
        button.SetBrush(TemplatedControl.ForegroundProperty, theme[view.Foreground ?? variant.Foreground]);
        button.SetBrush(TemplatedControl.BorderBrushProperty, border?.Resolve(theme.Palette));
        button.BorderThickness = new Thickness(border is null ? 0 : view.BorderWidth ?? theme.Button.BorderWidth);
        button.CornerRadius = new CornerRadius(view.CornerRadius ?? theme.Button.Radius);
        button.Padding = (view.Padding ?? theme.Button.Padding).ToAvalonia();
    }
}
