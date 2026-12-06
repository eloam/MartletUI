// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MartletUI.Reconciliation;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// The rows of a list as Avalonia sees them: the changes that each update raises.
/// </summary>
/// <remarks>
/// A node creates its control, an Avalonia object: these tests run in the headless session.
/// </remarks>
public class RowCollectionTests
{
    private const string KeyMarker = "/k";

    [AvaloniaFact]
    public void Rows_that_do_not_change_raise_nothing()
    {
        (RowCollection rows, List<NotifyCollectionChangedAction> changes) = Rows("a", "b", "c");

        rows.Update(Keyed("a", "b", "c"));

        Assert.Empty(changes);
    }

    [AvaloniaFact]
    public void A_row_keeps_its_entry_and_takes_its_new_view()
    {
        (RowCollection rows, _) = Rows("a", "b");
        RowEntry a = rows[0];
        View[] views = Keyed("a", "b");

        rows.Update(views);

        Assert.Same(a, rows[0]);
        Assert.Same(views[0], rows[0].View.Build());
    }

    [AvaloniaFact]
    public void Moving_one_row_raises_one_move_wherever_it_goes()
    {
        (RowCollection rows, List<NotifyCollectionChangedAction> changes) = Rows("a", "b", "c", "d");

        rows.Update(Keyed("d", "a", "b", "c"));
        rows.Update(Keyed("a", "b", "c", "d"));

        Assert.Equal([NotifyCollectionChangedAction.Move, NotifyCollectionChangedAction.Move], changes);
        Assert.Equal(["a", "b", "c", "d"], Keys(rows));
    }

    [AvaloniaFact]
    public void Inserting_and_removing_rows_raise_one_change_each()
    {
        (RowCollection rows, List<NotifyCollectionChangedAction> changes) = Rows("a", "b", "c");

        rows.Update(Keyed("new", "a", "c"));

        Assert.Equal([NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Add], changes);
        Assert.Equal(["new", "a", "c"], Keys(rows));
    }

    [AvaloniaFact]
    public void Many_changes_replace_the_rows_at_once()
    {
        string[] keys = [.. Enumerable.Range(0, RowCollection.MaxIncrementalChanges + 2).Select(i => $"{i}")];
        (RowCollection rows, List<NotifyCollectionChangedAction> changes) = Rows(keys);
        RowEntry first = rows[0];

        rows.Update(Keyed([.. keys.Reverse()]));

        Assert.Equal([NotifyCollectionChangedAction.Reset], changes);
        Assert.Equal(keys.Reverse(), Keys(rows));
        Assert.Same(first, rows[^1]);
    }

    [AvaloniaFact]
    public void Any_change_gives_the_new_order()
    {
        var random = new Random(20261206);
        List<string> keys = [.. Enumerable.Range(0, 50).Select(i => $"{i}")];
        int next = keys.Count;
        (RowCollection rows, List<NotifyCollectionChangedAction> changes) = Rows([.. keys]);

        for (int update = 0; update < 300; update++)
        {
            for (int change = random.Next(1, 6); change > 0; change--)
            {
                switch (random.Next(3))
                {
                    case 0:
                        keys.Insert(random.Next(keys.Count + 1), $"{next++}");
                        break;
                    case 1 when keys.Count > 0:
                        keys.RemoveAt(random.Next(keys.Count));
                        break;
                    default:
                        if (keys.Count > 0)
                        {
                            string moved = keys[random.Next(keys.Count)];
                            keys.Remove(moved);
                            keys.Insert(random.Next(keys.Count + 1), moved);
                        }

                        break;
                }
            }

            rows.Update(Keyed([.. keys]));

            Assert.Equal(keys, Keys(rows));
        }

        Assert.DoesNotContain(NotifyCollectionChangedAction.Reset, changes);
    }

    [AvaloniaFact]
    public void Two_rows_with_the_same_key_fail_and_leave_the_rows_as_they_were()
    {
        (RowCollection rows, List<NotifyCollectionChangedAction> changes) = Rows("a", "b");

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => rows.Update(Keyed("c", "c")));

        Assert.Contains("'c'", error.Message, StringComparison.Ordinal);
        Assert.Empty(changes);
        Assert.Equal(["a", "b"], Keys(rows));
    }

    // The rows of a list of texts keyed by their text, and the changes raised after.
    private static (RowCollection Rows, List<NotifyCollectionChangedAction> Changes) Rows(params string[] keys)
    {
        var rows = new RowCollection(new Node("list", ListAdapter.Instance, List(), _ => new Border()));
        rows.Update(Keyed(keys));
        List<NotifyCollectionChangedAction> changes = [];
        rows.CollectionChanged += (_, e) => changes.Add(e.Action);
        return (rows, changes);
    }

    private static View[] Keyed(params string[] keys) => [.. keys.Select(key => Text(key).Key(key))];

    private static string[] Keys(RowCollection rows) =>
        [.. rows.Select(row => row.Slot[(row.Slot.LastIndexOf(KeyMarker, StringComparison.Ordinal) + KeyMarker.Length)..])];
}
