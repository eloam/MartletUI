// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Globalization;
using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A scroll view of sections keyed by their titles, each a title and a body, under an introduction without a key; its
/// scroll position is bound to a state.
/// </summary>
/// <param name="count">The number of sections.</param>
public sealed partial class SectionsProbe(int count) : Component
{
    public string[] Sections { get; } =
        [.. Enumerable.Range(0, count).Select(i => string.Create(CultureInfo.InvariantCulture, $"Section {i}"))];

    [State] public partial string? Section { get; set; }

    public override View Body => ScrollView(() =>
    {
        Text("Introduction");
        ForEach(Sections, section =>
        {
            Text(section);
            Text($"The body of {section}");
        }, section => section);
    }).ScrollPosition(Bind.Section);
}
