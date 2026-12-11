// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;

namespace MartletUI.Views;

/// <summary>
/// Represents layered views, the last one on top: badges, overlays, modal panels.
/// </summary>
/// <param name="Children">The layers, from bottom to top.</param>
public sealed record ZStackView(IReadOnlyList<View> Children) : View
{
    /// <summary>
    /// Gets the position of the layers that are smaller than the stack.
    /// </summary>
    public Alignment Alignment { get; init; } = Alignment.Center;

    /// <summary>
    /// Gets a value indicating whether the layers are centered in the row that contains them, as far as their neighbors
    /// allow, rather than in their share of it: the title of a toolbar.
    /// </summary>
    internal bool IsCentered { get; init; }
}
