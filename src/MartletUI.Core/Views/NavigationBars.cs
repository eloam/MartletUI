// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Builds the bar of a navigation stack: the template of the theme, otherwise the standard bar.
/// </summary>
internal static class NavigationBars
{
    /// <summary>
    /// Builds the view of the bar of a navigation stack.
    /// </summary>
    /// <param name="state">The title of the screen on top and the way back.</param>
    /// <param name="theme">The look of the bar.</param>
    /// <returns>The view of the bar.</returns>
    public static View Build(NavigationBarState state, NavigationBarTheme theme) =>
        theme.Template is { } template ? template(state) : Standard(state, theme);

    // The back button, then the title, on a fixed height, above a separator.
    private static View Standard(NavigationBarState state, NavigationBarTheme theme) =>
        Ui.VStack(
                Ui.HStack(
                        state.CanGoBack
                            ? Ui.Button(BackLabel(state.BackTitle, theme), state.Back).Style(theme.BackButtonStyle)
                            : null,
                        state.Title is { } title ? Ui.Text(title).Font(theme.TitleStyle) : null)
                    .Spacing(theme.Spacing)
                    .Alignment(Align.Center)
                    .Height(theme.Height) with
                {
                    Padding = theme.Padding,
                },
                Ui.Divider().Background(theme.SeparatorColor).Height(theme.SeparatorWidth))
            .Spacing(0)
            .Background(theme.Background);

    private static string BackLabel(string? backTitle, NavigationBarTheme theme)
    {
        string label = backTitle ?? theme.BackLabel;
        return theme.BackGlyph.Length == 0 ? label : $"{theme.BackGlyph} {label}";
    }
}
