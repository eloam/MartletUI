// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A class named like the nested class of <see cref="LikeNamesProbe"/>.
/// </summary>
[SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "The name is the test.")]
internal static class LikeNamesProbe_Parts
{
    public static View Row() => Text("underscore");
}
