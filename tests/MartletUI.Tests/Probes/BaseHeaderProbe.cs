// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A component whose view methods a derived one overrides.
/// </summary>
public class BaseHeaderProbe : Component
{
    public override View Body => VStack(() =>
    {
        Header();
        Footer();
    });

    public virtual View Footer() => Text("base footer");

    protected virtual View Header() => Text("base header");
}
