// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Resolves the custom look of a control: the template set on the view, otherwise the template of the theme.
/// </summary>
internal static class ControlTemplates
{
    /// <summary>
    /// Builds the view of the template of a control, from the state of its Avalonia control.
    /// </summary>
    /// <param name="view">The view of the control.</param>
    /// <param name="theme">The theme of the control.</param>
    /// <param name="hovered">A value indicating whether the pointer is over the control.</param>
    /// <param name="pressed">A value indicating whether the control is pressed.</param>
    /// <param name="focused">A value indicating whether the control has the keyboard focus.</param>
    /// <returns>The view of the template, or <see langword="null"/> if the control keeps its standard look.</returns>
    public static View? Build(View view, Theme theme, bool hovered, bool pressed, bool focused) => view switch
    {
        ButtonView button when TemplateOf(button, theme) is { } template =>
            template(new ButtonState(button.Label, VariantOf(button, theme), hovered, pressed)
            {
                Content = button.Content ?? Ui.Text(button.Label),
            }),
        CheckboxView checkbox when (checkbox.CustomTemplate ?? theme.Checkbox.Template) is { } template =>
            template(new CheckboxState(checkbox.IsChecked, checkbox.Label, hovered, pressed)),
        TextFieldView field when TemplateOf(field, theme) is { } template =>
            template(new TextFieldState(field.Value, field.Placeholder, focused, hovered)),
        ToolbarView toolbar when (toolbar.CustomTemplate ?? theme.Toolbar.Template) is { } template =>
            template(toolbar.StateIn(theme)),
        _ => null,
    };

    /// <summary>
    /// Returns the template of a button: its own, otherwise the one of the theme.
    /// </summary>
    /// <param name="button">The view of the button.</param>
    /// <param name="theme">The theme of the button.</param>
    /// <returns>The template, or <see langword="null"/> if the button keeps its standard look.</returns>
    public static Func<ButtonState, View>? TemplateOf(ButtonView button, Theme theme) =>
        button.CustomTemplate ?? theme.Button.Template;

    /// <summary>
    /// Returns the template of a text field: its own, otherwise the one of the theme.
    /// </summary>
    /// <param name="field">The view of the text field.</param>
    /// <param name="theme">The theme of the text field.</param>
    /// <returns>The template, or <see langword="null"/> if the text field keeps its standard look.</returns>
    public static Func<TextFieldState, View>? TemplateOf(TextFieldView field, Theme theme) =>
        field.CustomTemplate ?? theme.TextField.Template;

    /// <summary>
    /// Returns the colors of a button: its custom colors, otherwise its named style, otherwise its built-in style.
    /// </summary>
    /// <param name="button">The view of the button.</param>
    /// <param name="theme">The theme of the button.</param>
    /// <returns>The colors of the button.</returns>
    public static ButtonVariant VariantOf(ButtonView button, Theme theme) =>
        button.Variant ?? (button.StyleName is { } name ? theme.Button[name] : theme.Button[button.Style]);

    /// <summary>
    /// Returns the colors of a toolbar: its custom colors, otherwise its named style, otherwise the standard style.
    /// </summary>
    /// <param name="toolbar">The view of the toolbar.</param>
    /// <param name="theme">The theme of the toolbar.</param>
    /// <returns>The colors of the toolbar.</returns>
    public static ToolbarVariant VariantOf(ToolbarView toolbar, Theme theme) =>
        toolbar.Variant ?? (toolbar.StyleName is { } name ? theme.Toolbar[name] : theme.Toolbar.Standard);
}
