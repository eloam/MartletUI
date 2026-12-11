// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Represents a bar of views side by side, with an optional title in its center.
/// </summary>
/// <remarks>
/// Its look is that of the theme (<see cref="ToolbarTheme"/>), which modifiers replace.
/// </remarks>
/// <param name="Children">The views of the bar, from left to right.</param>
public sealed record ToolbarView(IReadOnlyList<View> Children) : View
{
    // Keeps the place of the title apart from those of the views of the bar, which keep theirs when it appears.
    private const string TitleKey = "~title";

    /// <summary>
    /// Gets the view in the center of the bar, or <see langword="null"/> for none.
    /// </summary>
    public View? Title { get; init; }

    /// <summary>
    /// Gets the space between the views, or <see langword="null"/> for the spacing of the theme.
    /// </summary>
    public float? Spacing { get; init; }

    /// <summary>
    /// Gets the vertical alignment of the views in the bar.
    /// </summary>
    public Align CrossAlign { get; init; } = Align.Center;

    /// <summary>
    /// Gets custom colors for the bar; they take precedence over <see cref="StyleName"/>.
    /// </summary>
    public ToolbarVariant? Variant { get; init; }

    /// <summary>
    /// Gets the name of a toolbar style of the theme (<c>.Style("selection")</c>), or <see langword="null"/> for the
    /// standard style.
    /// </summary>
    public string? StyleName { get; init; }

    /// <summary>
    /// Gets the custom look of this bar; it takes precedence over the template of the theme.
    /// </summary>
    public Func<ToolbarState, View>? CustomTemplate { get; init; }

    /// <summary>
    /// Returns what the template of the bar receives, with the row that the standard look displays.
    /// </summary>
    /// <param name="theme">The theme of the bar.</param>
    /// <returns>The state of the bar.</returns>
    internal ToolbarState StateIn(Theme theme)
    {
        ToolbarVariant variant = ControlTemplates.VariantOf(this, theme);

        // A title without a text style of its own takes that of the theme.
        View? title = Title is TextView { TextStyle: null, TextStyleName: null } text
            ? text with { TextStyle = theme.Toolbar.TitleStyle }
            : Title;
        var content = new StackView(Axis.Horizontal, title is null ? Children : WithTitle(title))
        {
            Spacing = Spacing ?? theme.Toolbar.Spacing,
            CrossAlign = CrossAlign,
            Foreground = Foreground ?? variant.Foreground,
        };
        return new ToolbarState(content, Children, title, variant);
    }

    // The title takes the place of the first spacer, or the end of the row, where it grows: it is cut short when space
    // runs out, then centered in the row.
    private View[] WithTitle(View title)
    {
        View[] before = [.. Children.TakeWhile(child => child is not SpacerView)];
        ZStackView place = Ui.ZStack(title) with { Key = TitleKey, Grow = 1, IsCentered = true };
        return [.. before, place, .. Children.Skip(before.Length + 1)];
    }
}
