// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// Controls take their values from the resolved theme of their branch.
/// </summary>
public class ThemeTests
{
    private static readonly Theme s_light = Theme.Light;

    [AvaloniaFact]
    public void Text_uses_the_theme_font_and_color_unless_modified()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("corps"), Text("titre").Font(TextStyle.Title))));

        TextBlock body = t.TextShowing("corps");
        Assert.Equal(s_light.Typography.Body.Size, body.FontSize);
        Assert.Equal(s_light.Typography.Family, body.FontFamily.Name);
        Assert.Equal(s_light.Palette.Text.ToAvaloniaColor(), body.Foreground.ColorOf());

        TextBlock title = t.TextShowing("titre");
        Assert.Equal(s_light.Typography.Title.Size, title.FontSize);
        Assert.Equal((FontWeight)s_light.Typography.Title.Weight, title.FontWeight);
    }

    [AvaloniaFact]
    public void A_text_too_long_for_its_place_ends_with_an_ellipsis()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text(new string('m', 200)))), width: 200);

        TextBlock text = t.Texts.Single();

        Assert.True(text.Bounds.Width <= 200);
        Assert.True(text.TextLayout.TextLines[0].HasCollapsed);
    }

    [AvaloniaFact]
    public void A_button_takes_the_colors_of_its_style()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            HStack(Button("principal"), Button("secondaire").Style(Primitives.ButtonStyle.Secondary))));

        Button primary = t.ButtonLabeled("principal");
        Assert.Equal(s_light.Palette.Accent.ToAvaloniaColor(), primary.Background.ColorOf());
        Assert.Equal(s_light.Palette.OnAccent.ToAvaloniaColor(), primary.Foreground.ColorOf());
        Assert.Equal(new CornerRadius(s_light.Button.Radius), primary.CornerRadius);
        Assert.Equal(s_light.Palette.Secondary.ToAvaloniaColor(), t.ButtonLabeled("secondaire").Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_branch_can_declare_its_own_color_scheme()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(Text("clair"), VStack(Text("sombre")).ColorScheme(ColorScheme.Dark))));

        Assert.Equal(s_light.Palette.Text.ToAvaloniaColor(), t.TextShowing("clair").Foreground.ColorOf());
        Assert.Equal(Theme.Dark.Palette.Text.ToAvaloniaColor(), t.TextShowing("sombre").Foreground.ColorOf());
    }

    [AvaloniaFact]
    public void A_black_text_stays_black_in_a_dark_theme()
    {
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(Text("noir").Foreground(Primitives.Color.Black))), themes: Theme.Dark);

        Assert.Equal(Colors.Black, t.TextShowing("noir").Foreground.ColorOf());
    }

    [AvaloniaFact]
    public void The_window_background_is_the_page_color_of_the_root_theme()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Text("a").ColorScheme(ColorScheme.Dark)));

        Assert.Equal(Theme.Dark.Palette.Page.ToAvaloniaColor(), t.Host.Background.ColorOf());
    }

    // Colors, styles and dimensions added to the theme.

    private static readonly Theme s_custom = Theme.Light
        .Named("Test")
        .WithColor("success", "#00AA00")
        .WithTextStyle("caption", size: 10)
        .WithButtonStyle("success", new ButtonVariant(Background: "success", Foreground: ColorRole.OnAccent))
        .WithSpacing(20)
        with
    { DividerThickness = 3 };

    private static readonly Color s_success = Primitives.Color.Hex("#00AA00").ToAvaloniaColor();

    [AvaloniaFact]
    public void A_color_added_by_name_is_used_and_an_unknown_name_is_visible()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            Canvas(d => d.FillRect(d.Bounds, "success")).Size(20, 20),
            Canvas(d => d.FillRect(d.Bounds, "inconnue")).Size(20, 20)).Spacing(0)), themes: s_custom);

        Assert.Equal(s_success, t.PixelAt(10, 10));
        Assert.Equal(Palette.Missing.ToAvaloniaColor(), t.PixelAt(10, 30));
    }

    [AvaloniaFact]
    public void A_text_style_added_by_name_applies()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("petit").Font("caption"))), themes: s_custom);

        Assert.Equal(10, t.TextShowing("petit").FontSize);
    }

    [AvaloniaFact]
    public void A_button_style_added_by_name_applies()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Button("OK").Style("success"))), themes: s_custom);

        Assert.Equal(s_success, t.ButtonLabeled("OK").Background.ColorOf());
    }

    [Fact]
    public void A_number_is_a_name_like_any_other()
    {
        Primitives.Color added = "#00AA00";
        var spec = new TextStyleSpec(10);
        var variant = new ButtonVariant(added, added);

        Palette palette = Palette.Light.With("500", added).With("5", added);
        Typography typography = Theme.Light.Typography.With("500", spec).With("1", spec);
        ButtonTheme buttons = Theme.Light.Button.With("500", variant).With("1", variant);

        Assert.Equal(added, palette["500"]);
        Assert.Equal(added, palette["5"]);
        Assert.Equal(Palette.Light.TextMuted, palette.TextMuted);
        Assert.Equal(spec, typography["500"]);
        Assert.Equal(spec, typography["1"]);
        Assert.Equal(variant, buttons["500"]);
        Assert.Equal(variant, buttons["1"]);
        Assert.Equal(Theme.Light.Button.Secondary, buttons.Secondary);
    }

    [AvaloniaFact]
    public void The_default_spacing_and_divider_thickness_come_from_the_theme()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("a"), Text("b"), Divider())), themes: s_custom);

        Assert.Equal(t.BoundsOf(t.TextShowing("a")).Bottom + 20, t.BoundsOf(t.TextShowing("b")).Y);
        Assert.Equal(3, t.Controls.OfType<Avalonia.Controls.Border>().Last(b => b.Parent is Panels.FlexStack).Bounds.Height);
    }

    [AvaloniaFact]
    public void Dividers_take_the_look_of_the_theme()
    {
        Primitives.Color line = "#D00000";
        Theme look = Theme.Light.WithDivider(divider => divider with { Color = line, Thickness = 5 });
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Text("a"), Divider())), themes: look);

        Avalonia.Controls.Border divider =
            t.Controls.OfType<Avalonia.Controls.Border>().Last(b => b.Parent is Panels.FlexStack);
        Assert.Equal(line.ToAvaloniaColor(), divider.Background.ColorOf());
        Assert.Equal(5, divider.Bounds.Height);
    }

    [Fact]
    public void The_colors_and_dimensions_set_on_the_theme_are_those_of_its_parts()
    {
        Theme set = Theme.Light with
        {
            DividerColor = ColorRole.Accent,
            DividerThickness = 5,
            HoverOverlay = 0.2f,
            PressedOverlay = 0.4f,
        };
        Assert.Equal(new DividerTheme { Color = ColorRole.Accent, Thickness = 5 }, set.Divider);
        Assert.Equal(new TapTheme { HoverOverlay = 0.2f, PressedOverlay = 0.4f }, set.Tap);

        Theme changed = Theme.Light.WithDivider(_ => set.Divider).WithTap(_ => set.Tap);
        Assert.Equal(ColorRole.Accent, changed.DividerColor);
        Assert.Equal(5, changed.DividerThickness);
        Assert.Equal(0.2f, changed.HoverOverlay);
        Assert.Equal(0.4f, changed.PressedOverlay);
    }
}
