// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Runtime.CompilerServices;
using MartletUI.Primitives;

namespace MartletUI.Views;

/// <summary>
/// Represents a part of the view re-evaluated on its own: a component, a view method called in a block, a
/// <c>ForEach</c> item, an <c>Observe</c> block, or the path and the screens of a navigation stack.
/// </summary>
/// <remarks>
/// Only the state read in <see cref="Build"/> makes it re-evaluate. Modifiers apply to its content.
/// </remarks>
/// <param name="Build">The function that builds the content of the scope.</param>
public sealed record ScopeView(Func<View> Build) : View
{
    private static readonly ConditionalWeakTable<ScopeView, ZStackView> s_wrappers = [];

    /// <summary>
    /// Gets what the scope displays: a component instance, whose state survives the re-evaluations of its parent, or
    /// the name of a view method.
    /// </summary>
    internal object? Identity { get; init; }

    /// <summary>
    /// Gets the identity of the item of a <c>ForEach</c> row that has neither a key nor an identifier: its value, its
    /// instance, or the target of its binding.
    /// </summary>
    /// <remarks>
    /// Unlike a key, two rows may share it (two equal strings, the same object twice, structures whose text is the name
    /// of their type): the second one takes its place by its rank instead of failing the list.
    /// </remarks>
    internal string? ItemIdentity { get; init; }

    /// <summary>
    /// Gets the key of the item of a <c>ForEach</c> row as its key function or its identifier gave it, before
    /// <see cref="View.Key"/> turned it into text.
    /// </summary>
    /// <remarks>
    /// A scroll position names its rows by this key, in the type of its binding (<c>.ScrollPosition(Bind.FirstVisible)</c>).
    /// </remarks>
    internal object? ItemKey { get; init; }

    /// <summary>
    /// Gets the values that the content depends on besides the state it reads: the arguments of a view method.
    /// </summary>
    /// <remarks>
    /// When its parent is re-evaluated, a scope with inputs is re-evaluated only if they changed (<see cref="object.Equals(object?, object?)"/>),
    /// as SwiftUI compares the inputs of a view. Without inputs, a scope that is not a component is re-evaluated with its
    /// parent.
    /// </remarks>
    internal object? Inputs { get; init; }

    /// <summary>
    /// Gets a value indicating whether the content is built once, without recording the state it reads, and kept as long
    /// as the scope stays at its place.
    /// </summary>
    /// <remarks>
    /// The screen of a navigation entry whose destination creates a component: the component is created when the entry
    /// appears in the path, and keeps its state until the entry leaves it. The scope of the component itself follows its
    /// state.
    /// </remarks>
    internal bool BuildsOnce { get; init; }

    /// <summary>
    /// Returns the wrapper that carries the modifiers set on the scope (<c>counter.Padding(8)</c>).
    /// </summary>
    /// <remarks>
    /// The modifiers apply to a wrapper around the content, aligned to the top left. The wrapper is cached so that the
    /// same scope always gives the same instance: the engine compares views by reference.
    /// </remarks>
    /// <returns>The wrapper, or <see langword="null"/> if the scope has no modifier.</returns>
    internal ZStackView? ModifierWrapper()
    {
        var plain = new ScopeView(Build)
        {
            Identity = Identity,
            Inputs = Inputs,
            ItemIdentity = ItemIdentity,
            ItemKey = ItemKey,
            BuildsOnce = BuildsOnce,
        };
        if (this with { Key = null } == plain)
        {
            return null;
        }

        return s_wrappers.GetValue(this, scope =>
            new ZStackView([plain]) { Alignment = Alignment.TopLeft }.CopyFrom(scope) with { Key = null });
    }
}
