// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.State;

namespace MartletUI.Views;

/// <summary>
/// Represents the scroll position that a list or a scroll view binds: the key of the row at an anchor of the viewport.
/// </summary>
/// <remarks>
/// The binding is typed by the keys of the rows (<c>.ScrollPosition(Bind.FirstVisible)</c>, an <c>int?</c>); this class
/// hides that type from the engine, which handles the keys as objects.
/// </remarks>
internal sealed class ScrollPositionBinding
{
    private readonly Func<object?> _read;
    private readonly Action<object?> _write;
    private readonly Func<object?, object?> _valueOf;
    private readonly Func<object, bool> _accepts;

    private ScrollPositionBinding(
        Func<object?> read, Action<object?> write, Func<object?, object?> valueOf, Func<object, bool> accepts, Align anchor)
    {
        _read = read;
        _write = write;
        _valueOf = valueOf;
        _accepts = accepts;
        Anchor = anchor;
    }

    /// <summary>
    /// Gets the point of the viewport whose row the position names: its start, its center or its end.
    /// </summary>
    public Align Anchor { get; }

    /// <summary>
    /// Gets the key that the binding holds.
    /// </summary>
    public object? Key => _read();

    /// <summary>
    /// Creates the scroll position of a binding.
    /// </summary>
    /// <typeparam name="TKey">The type of the keys of the rows.</typeparam>
    /// <param name="binding">The binding of the key.</param>
    /// <param name="anchor">The point of the viewport whose row the position names.</param>
    /// <returns>The scroll position.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="anchor"/> is neither <see cref="Align.Start"/>,
    /// <see cref="Align.Center"/> nor <see cref="Align.End"/>.</exception>
    public static ScrollPositionBinding Of<TKey>(Binding<TKey?> binding, Align anchor)
    {
        if (anchor is not (Align.Start or Align.Center or Align.End))
        {
            throw new ArgumentOutOfRangeException(
                nameof(anchor), anchor, "The anchor of a scroll position must be 'Start', 'Center' or 'End'.");
        }

        return new ScrollPositionBinding(
            () => binding.Value,
            key => binding.Set(key is TKey typed ? typed : default),
            key => key is TKey typed ? typed : default(TKey),
            key => key is TKey,
            anchor);
    }

    /// <summary>
    /// Returns the key by which a scroll position names a view.
    /// </summary>
    /// <remarks>
    /// The key of a <c>ForEach</c> row is the key that its function or the identifier of its item gave, as it was
    /// given; the <see cref="View.Key"/> of the row is its text. The key of another view is its <see cref="View.Key"/>.
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <returns>The key of the view, or <see langword="null"/> if it has none.</returns>
    public static object? KeyOf(View view) => view is ScopeView { ItemKey: { } key } ? key : view.Key;

    /// <summary>
    /// Returns whether a key is of the type of the binding: the rows whose keys are of another type are not counted.
    /// </summary>
    /// <param name="key">The key of a row.</param>
    /// <returns><see langword="true"/> if the binding can hold the key; otherwise, <see langword="false"/>.</returns>
    public bool Accepts(object key) => _accepts(key);

    /// <summary>
    /// Returns the value that the binding holds once a key is written.
    /// </summary>
    /// <param name="key">The key of a row, or <see langword="null"/> for none.</param>
    /// <returns>The key, or the default value of the type of the keys for none.</returns>
    public object? ValueOf(object? key) => _valueOf(key);

    /// <summary>
    /// Writes a key to the binding.
    /// </summary>
    /// <param name="key">The key of a row, or <see langword="null"/> for none, which writes the default value of the type
    /// of the keys.</param>
    public void Write(object? key) => _write(key);
}
