// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Views;

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of the bar that a navigation stack draws above the screen on top: the back button, then the
/// title of the screen.
/// </summary>
/// <remarks>
/// The stack draws the bar when the screen on top has a title (<c>.NavigationTitle("Details")</c>) or when it can go back.
/// The back button shows the title of the screen below, or <see cref="BackLabel"/> when that screen has none.
/// </remarks>
/// <example>
/// <code>
/// theme.WithNavigationBar(bar =&gt; bar with { Background = ColorRole.Page, TitleStyle = TextStyle.Title })
/// </code>
/// </example>
public sealed record NavigationBarTheme
{
    /// <summary>
    /// Gets the standard look of the bar.
    /// </summary>
    public static readonly NavigationBarTheme Default = new();

    /// <summary>
    /// Gets the background of the bar.
    /// </summary>
    public ColorValue Background { get; init; } = ColorRole.Surface;

    /// <summary>
    /// Gets the color of the line that separates the bar from the screen.
    /// </summary>
    public ColorValue SeparatorColor { get; init; } = ColorRole.Border;

    /// <summary>
    /// Gets the thickness of the line that separates the bar from the screen; 0 draws no line.
    /// </summary>
    public float SeparatorWidth { get; init; } = 1;

    /// <summary>
    /// Gets the height of the bar, without its separator.
    /// </summary>
    public float Height { get; init; } = 44;

    /// <summary>
    /// Gets the space between the edges of the bar and its content.
    /// </summary>
    public Thickness Padding { get; init; } = new(8, 0);

    /// <summary>
    /// Gets the space between the back button and the title.
    /// </summary>
    public float Spacing { get; init; } = 8;

    /// <summary>
    /// Gets the text style of the title.
    /// </summary>
    public TextStyle TitleStyle { get; init; } = TextStyle.Headline;

    /// <summary>
    /// Gets the style of the back button.
    /// </summary>
    public ButtonStyle BackButtonStyle { get; init; } = ButtonStyle.Ghost;

    /// <summary>
    /// Gets the label of the back button when the screen below has no title.
    /// </summary>
    public string BackLabel { get; init; } = "Back";

    /// <summary>
    /// Gets the symbol shown before the label of the back button, or an empty string for none.
    /// </summary>
    public string BackGlyph { get; init; } = "‹";

    /// <summary>
    /// Gets the custom look of the bar, or <see langword="null"/> for the standard look.
    /// </summary>
    /// <remarks>
    /// The template receives the title, the label of the back button, whether the stack can go back and the action that
    /// goes back, and returns any view; the stack shows it above the screen on top, at its natural height.
    /// </remarks>
    public Func<NavigationBarState, View>? Template { get; init; }
}
