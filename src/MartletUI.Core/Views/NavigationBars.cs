// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Builds the bar that a screen can show at its top: ordinary views, which an application can write itself.
/// </summary>
internal static class NavigationBars
{
    private const string BackGlyph = "‹";
    private const float Height = 44;
    private const float Inset = 8;
    private const float Spacing = 8;

    /// <summary>
    /// Builds the view of the bar: a back button, then the title, above a separator.
    /// </summary>
    /// <param name="title">The title of the screen.</param>
    /// <param name="back">The label of the back button, or <see langword="null"/> for none.</param>
    /// <returns>The view of the bar.</returns>
    public static StackView Build(string title, string? back) =>
        Ui.VStack(
                Ui.HStack(
                        back is null
                            ? null
                            : Ui.Button($"{BackGlyph} {back}", () => Navigation.Back()).Style(ButtonStyle.Ghost),
                        Ui.Text(title).Font(TextStyle.Headline))
                    .Spacing(Spacing)
                    .Alignment(Align.Center)
                    .Padding(Inset, 0)
                    .Height(Height),
                Ui.Divider())
            .Spacing(0)
            .Background(ColorRole.Surface);
}
