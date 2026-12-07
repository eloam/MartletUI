// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.


using System.Globalization;
using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A root view that shows its bound zoom and changes it by 1 with a button, as a status bar and a toolbar would.
/// </summary>
public sealed partial class ZoomLabelProbe : Component
{
    [State] public partial double Zoom { get; set; } = 1;

    public override View Body =>
        VStack(
                Text(Zoom.ToString(CultureInfo.InvariantCulture)).Key("zoom"),
                Button("+1", () => Zoom += 1))
            .Zoom(Bind.Zoom);
}
