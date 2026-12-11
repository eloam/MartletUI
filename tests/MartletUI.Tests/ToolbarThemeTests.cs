// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Headless.XUnit;
using MartletUI.Panels;
using MartletUI.Primitives;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;
using Color = MartletUI.Primitives.Color;
using Rect = Avalonia.Rect;
using Theme = MartletUI.Theming.Theme;

namespace MartletUI.Tests;

/// <summary>
/// The theme gives toolbars their look (<see cref="ToolbarTheme"/>): dimensions, styles by name and template, as for
/// buttons; the modifiers of a toolbar replace it.
/// </summary>
public class ToolbarThemeTests
{
    private const double WindowWidth = 400;

    // The bounds of controls are compared to the pixel.
    private const int Pixels = 0;

    private static readonly Color s_fill = "#FFE08A";
    private static readonly Color s_ink = "#1E40AF";
    private static readonly Color s_line = "#D00000";

    private static readonly Theme s_look = Theme.Light.WithToolbar(bar => bar with
    {
        Standard = new(s_fill, s_ink, s_line),
        Height = 60,
        Padding = new(20, 0),
        Spacing = 30,
        BorderWidth = new(0, 0, 0, 3),
        Radius = 5,
        TitleStyle = TextStyle.Title,
    });

    [AvaloniaFact]
    public void The_theme_gives_toolbars_their_look()
    {
        using MartletTestHost t = Show(s_look, Toolbar(Button("a"), Button("b")).Title("Title"));

        Surface bar = BarOf(t);
        Assert.Equal(s_fill.ToAvaloniaColor(), bar.Background.ColorOf());
        Assert.Equal(s_line.ToAvaloniaColor(), bar.BorderBrush.ColorOf());
        Assert.Equal(new Avalonia.Thickness(0, 0, 0, 3), bar.BorderThickness);
        Assert.Equal(new CornerRadius(5), bar.CornerRadius);
        Assert.Equal(s_ink.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());
        Assert.Equal(s_look.Typography.Title.Size, t.TextShowing("Title").FontSize);

        Rect first = t.BoundsOf(t.ButtonLabeled("a"));
        Assert.Equal(60, t.BoundsOf(bar).Height, Pixels);
        Assert.Equal(20, first.Left, Pixels);
        Assert.Equal(30, t.BoundsOf(t.ButtonLabeled("b")).Left - first.Right, Pixels);
    }

    [AvaloniaFact]
    public void The_modifiers_of_a_toolbar_win_over_the_theme()
    {
        Color fill = "#101010";
        Color ink = "#FAFAFA";
        Color line = "#00D000";
        using MartletTestHost t = Show(s_look, Toolbar(Button("a"), Button("b"))
            .Title(Text("Title").Font(TextStyle.Small))
            .Background(fill)
            .Foreground(ink)
            .Border(line, 2)
            .Radius(9)
            .Height(80)
            .Padding(10, 0)
            .Spacing(4));

        Surface bar = BarOf(t);
        Assert.Equal(fill.ToAvaloniaColor(), bar.Background.ColorOf());
        Assert.Equal(line.ToAvaloniaColor(), bar.BorderBrush.ColorOf());
        Assert.Equal(new Avalonia.Thickness(2), bar.BorderThickness);
        Assert.Equal(new CornerRadius(9), bar.CornerRadius);
        Assert.Equal(ink.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());
        Assert.Equal(s_look.Typography.Small.Size, t.TextShowing("Title").FontSize);

        Rect first = t.BoundsOf(t.ButtonLabeled("a"));
        Assert.Equal(80, t.BoundsOf(bar).Height, Pixels);
        Assert.Equal(12, first.Left, Pixels);
        Assert.Equal(4, t.BoundsOf(t.ButtonLabeled("b")).Left - first.Right, Pixels);
    }

    [AvaloniaFact]
    public void A_toolbar_takes_the_colors_of_a_style_of_the_theme()
    {
        Theme look = Theme.Light.WithToolbarStyle("selection", new(s_fill, s_ink, s_line));
        using MartletTestHost t = Show(look, Toolbar().Title("Title").Style("Selection"));

        Assert.Equal(s_fill.ToAvaloniaColor(), BarOf(t).Background.ColorOf());
        Assert.Equal(s_line.ToAvaloniaColor(), BarOf(t).BorderBrush.ColorOf());
        Assert.Equal(new Avalonia.Thickness(0, 0, 0, 1), BarOf(t).BorderThickness);
        Assert.Equal(s_ink.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());
    }

    [AvaloniaFact]
    public void A_toolbar_takes_colors_of_its_own_rather_than_those_of_a_style()
    {
        Theme look = Theme.Light.WithToolbarStyle("selection", new(s_line));
        using MartletTestHost t = Show(look, Toolbar().Style("selection").Style(new ToolbarVariant(s_fill)));

        Assert.Equal(s_fill.ToAvaloniaColor(), BarOf(t).Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_toolbar_with_an_unknown_style_takes_the_standard_one()
    {
        using MartletTestHost t = Show(s_look, Toolbar().Style("unknown"));

        Assert.Equal(s_fill.ToAvaloniaColor(), BarOf(t).Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_style_added_to_a_theme_keeps_the_others()
    {
        ToolbarTheme look = ToolbarTheme.Default
            .With("first", new(s_fill))
            .With("second", new(s_line));

        Assert.Equal(new ToolbarVariant(s_fill), look["FIRST"]);
        Assert.Equal(new ToolbarVariant(s_line), look["second"]);
        Assert.Equal(ToolbarTheme.Default.Standard, look["third"]);
    }

    [AvaloniaFact]
    public void A_toolbar_takes_the_look_of_the_theme_of_its_branch()
    {
        using MartletTestHost t = Show(Theme.Light, Toolbar().Theme(s_look));

        Assert.Equal(s_fill.ToAvaloniaColor(), BarOf(t).Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_template_of_the_theme_replaces_the_look_of_toolbars_and_keeps_their_views()
    {
        int clicks = 0;
        Theme look = s_look.WithToolbar(bar => bar with
        {
            Template = state => VStack(state.Content.Background(state.Variant.Background), Box().Height(7)).Spacing(0),
        });
        using MartletTestHost t = Show(
            look, Toolbar(Button("a", () => clicks++), Spacer(), Button("b")).Title("Title").Background("#101010"));

        t.ClickButton("a");

        Assert.Equal(1, clicks);
        Surface bar = t.Controls.OfType<Surface>().First();
        Assert.Null(bar.Background);
        Assert.Equal(default, bar.BorderThickness);
        Assert.Equal(default, bar.CornerRadius);
        Assert.Equal(s_fill.ToAvaloniaColor(), BarOf(t).Background.ColorOf());

        // The size of the template: the buttons and the box, without the height and the padding of the theme.
        double button = t.BoundsOf(t.ButtonLabeled("a")).Height;
        double title = t.BoundsOf(t.TextShowing("Title")).Height;
        Assert.Equal(new Rect(0, 0, WindowWidth, Math.Max(button, title) + 7), t.BoundsOf(bar));
        Assert.Equal(0, t.BoundsOf(t.ButtonLabeled("a")).Left, Pixels);
        Assert.Equal(WindowWidth, t.BoundsOf(t.ButtonLabeled("b")).Right, Pixels);
        Assert.Equal(WindowWidth / 2, t.BoundsOf(t.TextShowing("Title")).Center.X, Pixels);
        Assert.Equal(s_ink.ToAvaloniaColor(), t.TextShowing("Title").Foreground.ColorOf());
        Assert.Equal(look.Typography.Title.Size, t.TextShowing("Title").FontSize);
    }

    [AvaloniaFact]
    public void A_template_places_the_title_and_the_views_itself()
    {
        using MartletTestHost t = Show(Theme.Light, Toolbar(Button("a"), Button("b"))
            .Title("Title")
            .Template(state => HStack([state.Title, .. state.Items])));

        Rect title = t.BoundsOf(t.TextShowing("Title"));
        Assert.Equal(0, title.Left, Pixels);
        Assert.Equal(title.Right + Theme.Light.Spacing, t.BoundsOf(t.ButtonLabeled("a")).Left, Pixels);
    }

    [AvaloniaFact]
    public void A_template_on_the_toolbar_wins_over_the_theme()
    {
        Theme look = Theme.Light.WithToolbar(bar => bar with { Template = _ => Text("theme") });
        using MartletTestHost t = Show(
            look, VStack(Toolbar(Button("a")), Toolbar(Button("b")).Template(_ => Text("toolbar"))));

        Assert.Equal(["theme", "toolbar"], t.Texts.Select(text => text.Text));
    }

    [AvaloniaFact]
    public void A_toolbar_takes_back_the_look_of_the_theme_when_its_template_goes()
    {
        bool templated = true;
        var probe = new ViewProbe(() => VStack(Bar(), Spacer()));
        using var t = new MartletTestHost(probe, WindowWidth, themes: s_look);
        Assert.True(t.HasText("template"));

        templated = false;
        t.Host.Reload();
        t.Settle();

        Assert.False(t.HasText("template"));
        Assert.Equal(s_fill.ToAvaloniaColor(), BarOf(t).Background.ColorOf());
        Assert.Equal(60, t.BoundsOf(BarOf(t)).Height, Pixels);

        ToolbarView Bar() => templated ? Toolbar(Button("a")).Template(_ => Text("template")) : Toolbar(Button("a"));
    }

    [AvaloniaFact]
    public void A_click_on_a_toolbar_runs_its_action()
    {
        int taps = 0;
        using MartletTestHost t = Show(Theme.Light, Toolbar().Title("Title").OnTap(() => taps++));

        t.Click(BarOf(t));

        Assert.Equal(1, taps);
    }

    // A window with the view at its top, in the theme.
    private static MartletTestHost Show(Theme theme, View view) =>
        new(new ViewProbe(() => VStack(view, Spacer()).Spacing(0)), WindowWidth, themes: theme);

    // The surface that draws the look of the bar, around its row.
    private static Surface BarOf(MartletTestHost t) =>
        (Surface)t.Controls.OfType<FlexStack>().Single(stack => stack.Axis == Axis.Horizontal).Parent!;
}
