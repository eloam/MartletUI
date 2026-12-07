// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.


using MartletUI.State;
using MartletUI.Theming;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A root view whose zoom is bound to a state, with a 100 × 40 box of the accent color at the top left, and a menu item
/// that zooms by its own step with the shortcut Ctrl+=.
/// </summary>
public sealed partial class ZoomProbe : Component
{
    // The step of the menu item, unlike the 0.1 of the built-in shortcuts.
    public const double MenuStep = 0.5;

    [State] public partial double Zoom { get; set; } = 1;

    public override View Body =>
        VStack(
                Box().Size(100, 40).Background(ColorRole.Accent),
                MenuBar(Menu("&Affichage", MenuItem("&Agrandir", () => Zoom += MenuStep).Shortcut("Ctrl+="))))
            .Zoom(Bind.Zoom);
}
