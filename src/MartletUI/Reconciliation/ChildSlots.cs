// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Buffers;
using System.Globalization;
using System.Text;
using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Gives the children of a container their places: the name under which each child finds the node that held it at the
/// previous update, so that it keeps its control, focus and hover when a sibling appears, disappears or moves.
/// </summary>
/// <remarks>
/// The place of a child comes from, in this order:
/// <list type="number">
/// <item><description>its <c>Key</c>: <c>parent/kdetails</c>;</description></item>
/// <item><description>an identity it already has, a component by its instance, a view method by its name, a list item
/// without a key by its value or its instance, a bound control by the property of its binding: <c>parent/o#7</c>,
/// <c>parent/oapple</c>, <c>parent/o#3:Email</c>;</description></item>
/// <item><description>otherwise its view type and its rank among the children of that type that the first two rules did
/// not place: <c>parent/tTextView#0</c>, so that a view of another type that appears before it does not shift
/// it.</description></item>
/// </list>
/// Each rule has its own prefix, so a key that looks like a rank (a row keyed by the id 0) never takes the place of
/// another child. Two children that share an identity (the same view method called twice, two fields bound to the same
/// property, two equal items of a list) fall back to their rank; two children that share a key are an error.
///
/// A key or an identity can be any text, such as the name of a file: the characters that separate the parts of a path
/// are escaped in it, so that the child keyed <c>docs/readme.md</c> is not taken for a child of the one keyed
/// <c>docs</c>.
/// </remarks>
/// <param name="parentId">The path of the container.</param>
internal sealed class ChildSlots(string parentId)
{
    private const string KeyPrefix = "k";
    private const string IdentityPrefix = "o";
    private const string RankPrefix = "t";

    // Separates the type of a view from its rank, and the owner of a bound property from its name.
    private const char RankSeparator = '#';
    private const char PropertySeparator = ':';

    // Separates the path of a container from the places of its children.
    private const char PathSeparator = '/';

    // Starts the code of a character that a key or an identity may not contain as it is.
    private const char EscapeMark = '%';

    private static readonly SearchValues<char> s_reserved = SearchValues.Create(
        [PathSeparator, EscapeMark, .. Reconciler.ScopeContentSuffix, .. Reconciler.TemplateSuffix]);

    private readonly HashSet<string> _taken = [];
    private readonly Dictionary<Type, int> _ranks = [];

    /// <summary>
    /// Returns the place of the next child of the container.
    /// </summary>
    /// <param name="view">The view of the child.</param>
    /// <returns>The path of the place of the child.</returns>
    /// <exception cref="InvalidOperationException">Another child of the container has the same key.</exception>
    public string Of(View view)
    {
        if (view.Key is { } key)
        {
            string keyed = $"{parentId}{PathSeparator}{KeyPrefix}{Escape(key)}";
            if (!_taken.Add(keyed))
            {
                throw new InvalidOperationException(
                    $"Two children of the same container have the key '{key}'. Give each child a unique key.");
            }

            return keyed;
        }

        if (IdentityOf(view) is { } identity)
        {
            string identified = $"{parentId}{PathSeparator}{IdentityPrefix}{Escape(identity)}";
            if (_taken.Add(identified))
            {
                return identified;
            }
        }

        Type type = view.GetType();
        _ranks.TryGetValue(type, out int rank);
        _ranks[type] = rank + 1;
        string ranked = $"{parentId}{PathSeparator}{RankPrefix}{type.Name}{RankSeparator}{rank.ToString(CultureInfo.InvariantCulture)}";
        _taken.Add(ranked);
        return ranked;
    }

    /// <summary>
    /// Returns whether a node displays the child at a place: the child itself, or a view of its content when the child
    /// is a scope whose views take their places among the children of the container.
    /// </summary>
    /// <param name="place">The place of the child.</param>
    /// <param name="slot">The place of the node.</param>
    /// <returns><see langword="true"/> if the node displays the child; otherwise, <see langword="false"/>.</returns>
    public static bool Displays(string place, string slot) =>
        slot == place
        || (slot.StartsWith(place, StringComparison.Ordinal)
            && slot.AsSpan(place.Length).StartsWith($"{Reconciler.ScopeContentSuffix}{PathSeparator}", StringComparison.Ordinal));

    /// <summary>
    /// Returns whether a node is at a place or below it: in the content of the scope at that place, among the children of
    /// the container at that place (rows of a list included), or in the template of its control.
    /// </summary>
    /// <param name="place">The place.</param>
    /// <param name="id">The path of the node.</param>
    /// <returns><see langword="true"/> if the node is at the place or below it; otherwise, <see langword="false"/>.</returns>
    public static bool Contains(string place, string id)
    {
        if (!id.StartsWith(place, StringComparison.Ordinal))
        {
            return false;
        }

        ReadOnlySpan<char> rest = id.AsSpan(place.Length);
        return rest.IsEmpty
            || rest[0] == PathSeparator
            || rest.StartsWith(Reconciler.ScopeContentSuffix, StringComparison.Ordinal)
            || rest.StartsWith(Reconciler.TemplateSuffix, StringComparison.Ordinal);
    }

    // A component by its instance, a view method by its name, a list item without a key by its value or its instance, a
    // bound control by the property of its binding.
    private static string? IdentityOf(View view) => view switch
    {
        ScopeView { ItemIdentity: { } item } => item,
        ScopeView { Identity: { } identity } => ReferenceKeys.Of(identity),
        { BindingTarget: { } target } => $"{ReferenceKeys.Of(target.Owner)}{PropertySeparator}{target.Property}",
        _ => null,
    };

    // Replaces the characters that separate the parts of a path with their codes, as an address does: "docs/a" becomes
    // "docs%2Fa".
    private static string Escape(string text)
    {
        if (!text.AsSpan().ContainsAny(s_reserved))
        {
            return text;
        }

        var escaped = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            if (s_reserved.Contains(character))
            {
                escaped.Append(EscapeMark).Append(((int)character).ToString("X2", CultureInfo.InvariantCulture));
            }
            else
            {
                escaped.Append(character);
            }
        }

        return escaped.ToString();
    }
}
