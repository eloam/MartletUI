// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Views;

/// <summary>
/// Represents what the template of the bar of a navigation stack receives: the title of the screen on top and the way
/// back.
/// </summary>
/// <example>
/// <code>
/// Template = bar =&gt; HStack(
///         bar.CanGoBack ? Button("←", bar.Back).Style(ButtonStyle.Ghost) : null,
///         Text(bar.Title ?? "").Font(TextStyle.Headline))
///     .Padding(8)
/// </code>
/// </example>
/// <param name="Title">The title of the screen on top, or <see langword="null"/> if it has none.</param>
/// <param name="BackTitle">The label of the back button: the title of the screen below, or the label of the theme when
/// that screen has none; <see langword="null"/> when the stack cannot go back.</param>
/// <param name="CanGoBack">A value indicating whether a screen is pushed on the root, so that the stack can go back.</param>
/// <param name="Back">The action that goes back: it removes the last item of the path.</param>
public sealed record NavigationBarState(string? Title, string? BackTitle, bool CanGoBack, Action Back);
