// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Design;

/// <summary>
/// Provides the reusable pieces of view of the sample, without state: plain functions that return a view. Each piece
/// has its own file: the card here, the progress ring and the segmented picker next to it.
/// </summary>
public static partial class Widgets
{
    /// <summary>
    /// Creates a card: always the full width, even when its content does not stretch.
    /// </summary>
    /// <param name="children">The views of the card, from top to bottom.</param>
    /// <returns>The card.</returns>
    public static StackView Card(params View?[] children) => Decorate(VStack(children));

    /// <summary>
    /// Creates a card whose content is a block, as with the containers of the framework.
    /// </summary>
    /// <example>
    /// <code>
    /// Card(() =&gt;
    /// {
    ///     Title();
    ///     if (HasMore)
    ///         Details();
    /// })
    /// </code>
    /// </example>
    /// <param name="content">The block, whose views are those of the card.</param>
    /// <returns>The card.</returns>
    public static StackView Card([ViewBuilder] Action content) => Decorate(VStack(content));



    private static StackView Decorate(StackView content) =>
        content
            .Spacing(12)
            .Padding(16)
            .Background(ColorRole.Surface)
            .Border(ColorRole.Border)
            .Radius(10)
            .FillWidth();
}
