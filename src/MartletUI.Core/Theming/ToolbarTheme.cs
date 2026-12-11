// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Views;

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of toolbars: the standard style, styles added by name, and dimensions.
/// </summary>
/// <remarks>
/// A style added with <c>theme.WithToolbarStyle("selection", variant)</c> is used with <c>.Style("selection")</c>.
/// </remarks>
public sealed record ToolbarTheme
{
    /// <summary>
    /// Gets the standard toolbar look.
    /// </summary>
    public static readonly ToolbarTheme Default = new();

    /// <summary>
    /// Gets the colors of toolbars without a style of their own.
    /// </summary>
    public ToolbarVariant Standard { get; init; } = new(ColorRole.Surface);

    /// <summary>
    /// Gets the height of a toolbar; it grows with its views when they are taller.
    /// </summary>
    public float Height { get; init; } = 44;

    /// <summary>
    /// Gets the space between the border and the views.
    /// </summary>
    public Thickness Padding { get; init; } = new(8, 0);

    /// <summary>
    /// Gets the space between the views, or <see langword="null"/> for the spacing of the theme.
    /// </summary>
    public float? Spacing { get; init; }

    /// <summary>
    /// Gets the border thickness of each side, for styles that have a border: a line below the toolbar by default.
    /// </summary>
    public Thickness BorderWidth { get; init; } = new(0, 0, 0, 1);

    /// <summary>
    /// Gets the corner radius.
    /// </summary>
    public float Radius { get; init; }

    /// <summary>
    /// Gets the text style of the title.
    /// </summary>
    public TextStyle TitleStyle { get; init; } = TextStyle.Headline;

    /// <summary>
    /// Gets the custom look of every toolbar of the theme, or <see langword="null"/> for the standard look.
    /// </summary>
    /// <remarks>
    /// The template draws the bar and places <see cref="ToolbarState.Content"/> where the views and the title appear.
    /// </remarks>
    public Func<ToolbarState, View>? Template { get; init; }

    /// <summary>
    /// Gets the styles added by name; names are case-insensitive.
    /// </summary>
    public IReadOnlyDictionary<string, ToolbarVariant> Custom { get; init; } =
        new Dictionary<string, ToolbarVariant>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the colors of a style by name.
    /// </summary>
    /// <param name="name">The name of the style, case-insensitive.</param>
    /// <returns>The colors of the style, or those of the standard style if the name is unknown.</returns>
    public ToolbarVariant this[string name] =>
        Custom.TryGetValue(name, out ToolbarVariant? variant) ? variant : Standard;

    /// <summary>
    /// Returns a copy of this theme with a style added or replaced.
    /// </summary>
    /// <param name="name">The name of the style.</param>
    /// <param name="variant">The colors of the style.</param>
    /// <returns>The updated theme.</returns>
    public ToolbarTheme With(string name, ToolbarVariant variant) => this with
    {
        Custom = new Dictionary<string, ToolbarVariant>(Custom, StringComparer.OrdinalIgnoreCase) { [name] = variant },
    };
}
