// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A list whose rows call a view method of the component, which reads a plain field announced by <c>Refresh()</c>.
/// </summary>
public sealed class RowMethodProbe : Component
{
    private string _note = "note 1";

    public override View Body => List([1, 2], row => VStack(() => { Note(row); }));

    public void ChangeNote(string note)
    {
        _note = note;
        Refresh();
    }

    private View Note(int row) => Text($"{row} {_note}");
}
