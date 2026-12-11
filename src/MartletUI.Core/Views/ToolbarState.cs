// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Represents what a toolbar template receives: the views of the bar, its title and the colors of its style.
/// </summary>
/// <remarks>
/// The template draws the bar (background, border, height…) and places <see cref="Content"/> where the views and the
/// title appear; or it places <see cref="Items"/> and <see cref="Title"/> itself.
/// </remarks>
/// <example>
/// <code>
/// Template = t =&gt; VStack(
///         t.Content.Padding(12, 8).Background(t.Variant.Background),
///         Divider().Height(2).Background(ColorRole.Accent))
///     .Spacing(0)
/// </code>
/// </example>
/// <param name="Content">The row of the bar: its views, with the title in the center.</param>
/// <param name="Items">The views of the bar without the title, from left to right.</param>
/// <param name="Title">The title, or <see langword="null"/> for none.</param>
/// <param name="Variant">The colors of the style of the bar.</param>
public sealed record ToolbarState(StackView Content, IReadOnlyList<View> Items, View? Title, ToolbarVariant Variant);
