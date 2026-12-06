// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;

namespace MartletUI.Tests.Probes;

/// <summary>
/// An item of a list, whose title and check state are state of their own.
/// </summary>
public sealed partial class ListItem(int id)
{
    public int Id { get; } = id;

    [State] public partial bool Done { get; set; }

    [State] public partial string Title { get; set; } = $"Item {id}";
}
