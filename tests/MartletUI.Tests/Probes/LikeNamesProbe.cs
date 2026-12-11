// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A block that calls two view methods whose full names differ only by a dot and an underscore.
/// </summary>
public sealed class LikeNamesProbe : Component
{
    public override View Body => VStack(() =>
    {
        Parts.Row();
        LikeNamesProbe_Parts.Row();
    });

    internal static class Parts
    {
        public static View Row() => Text("nested");
    }
}
