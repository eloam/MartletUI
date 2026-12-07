// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;

namespace MartletUI.Widgets;

/// <summary>
/// Represents a row of a list or a child of a scroll view that a scroll position can name: its key and its controls.
/// </summary>
/// <param name="Key">The key of the row (see <see cref="Views.ScrollPositionBinding.KeyOf"/>).</param>
/// <param name="Controls">The controls that display the row: one, or several for a scope whose views take their places
/// among the children of the scroll view.</param>
internal readonly record struct ScrollTarget(object Key, IReadOnlyList<Control> Controls);
