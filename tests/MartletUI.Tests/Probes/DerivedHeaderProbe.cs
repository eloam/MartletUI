// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A component whose view methods show, in a block, the view of the method that they override.
/// </summary>
public sealed class DerivedHeaderProbe : BaseHeaderProbe
{
    public override View Footer() => VStack(() =>
    {
        base.Footer().Padding(2);
        Text("derived footer");
    });

    protected override View Header() => VStack(() =>
    {
        Show(base.Header());
        Text("derived header");
    });
}
