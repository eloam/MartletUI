// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Headless.XUnit;
using MartletUI.Primitives;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// A modifier that can be written in several ways (a value, a name) is still one modifier: the last one written wins,
/// and that of a view wins over that of its group.
/// </summary>
public class LastModifierTests
{
    private static readonly ButtonVariant s_buttonColors = Theme.Light.Button.Secondary with { Background = "#D00000" };

    private static readonly ToolbarVariant s_toolbarColors =
        Theme.Light.Toolbar.Standard with { Background = "#D00000" };

    private static readonly ThemeFamily s_family = new("Family", Theme.Light, Theme.Dark);

    [Fact]
    public void The_last_style_of_a_button_wins()
    {
        ButtonView button = Button("OK");

        Assert.Equal(Theme.Light.Button.Ghost, ColorsOf(button.Style("primary").Style(ButtonStyle.Ghost)));
        Assert.Equal(Theme.Light.Button.Ghost, ColorsOf(button.Style(s_buttonColors).Style(ButtonStyle.Ghost)));
        Assert.Equal(Theme.Light.Button.Ghost, ColorsOf(button.Style(s_buttonColors).Style("ghost")));
        Assert.Equal(s_buttonColors, ColorsOf(button.Style("ghost").Style(s_buttonColors)));

        static ButtonVariant ColorsOf(ButtonView view) => ControlTemplates.VariantOf(view, Theme.Light);
    }

    [Fact]
    public void The_last_style_of_a_toolbar_wins()
    {
        Theme look = Theme.Light.WithToolbarStyle("bar", Theme.Light.Toolbar.Standard with { Background = "#00D000" });
        ToolbarView toolbar = Toolbar(Button("a"));

        Assert.Equal(look.Toolbar["bar"], ColorsOf(toolbar.Style(s_toolbarColors).Style("bar")));
        Assert.Equal(s_toolbarColors, ColorsOf(toolbar.Style("bar").Style(s_toolbarColors)));

        ToolbarVariant ColorsOf(ToolbarView view) => ControlTemplates.VariantOf(view, look);
    }

    [AvaloniaFact]
    public void The_last_font_of_a_text_wins()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            Text("a").Font("small").Font(TextStyle.Title),
            Text("b").Font(TextStyle.Title).Font("small"))));

        Assert.Equal(Theme.Light.Typography.Title.Size, t.TextShowing("a").FontSize);
        Assert.Equal(Theme.Light.Typography.Small.Size, t.TextShowing("b").FontSize);
    }

    [Fact]
    public void The_last_theme_of_a_view_wins()
    {
        TextView text = Text("a");

        Assert.Equal((null, null, "Sable"), ThemeOf(text.Theme(Theme.Dark).Theme("Sable")));
        Assert.Equal((null, null, "Sable"), ThemeOf(text.Theme(s_family).Theme("Sable")));
        Assert.Equal((null, s_family, null), ThemeOf(text.Theme(Theme.Dark).Theme(s_family)));
        Assert.Equal((null, s_family, null), ThemeOf(text.Theme("Sable").Theme(s_family)));
        Assert.Equal((Theme.Dark, null, null), ThemeOf(text.Theme("Sable").Theme(Theme.Dark)));
        Assert.Equal((Theme.Dark, null, null), ThemeOf(text.Theme(s_family).Theme(Theme.Dark)));
    }

    [AvaloniaFact]
    public void The_font_of_a_view_wins_over_that_of_its_group()
    {
        using var t = new MartletTestHost(new ViewProbe(() => VStack(
            Group(Text("a").Font(TextStyle.Title), Text("b")).Font("small"),
            Group(Text("c").Font("small"), Text("d")).Font(TextStyle.Title))));

        Assert.Equal(Theme.Light.Typography.Title.Size, t.TextShowing("a").FontSize);
        Assert.Equal(Theme.Light.Typography.Small.Size, t.TextShowing("b").FontSize);
        Assert.Equal(Theme.Light.Typography.Small.Size, t.TextShowing("c").FontSize);
        Assert.Equal(Theme.Light.Typography.Title.Size, t.TextShowing("d").FontSize);
    }

    [AvaloniaFact]
    public void The_theme_of_a_view_wins_over_that_of_its_group()
    {
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(
                Group(Text("a").Theme("Sable"), Text("b").Theme(Theme.Dark), Text("c"))
                    .Theme(Theme.Light)
                    .ColorScheme(ColorScheme.Light))),
            themes: TestThemes.Create());

        AssertInk(TestThemes.Of("Sable", ColorScheme.Light), "a");

        // An exact theme keeps its own color scheme.
        AssertInk(Theme.Dark, "b");
        AssertInk(Theme.Light, "c");

        void AssertInk(Theme theme, string text) =>
            Assert.Equal(theme.Palette.Text.ToAvaloniaColor(), t.TextShowing(text).Foreground.ColorOf());
    }

    private static (Theme? Theme, ThemeFamily? Family, string? Name) ThemeOf(View view) =>
        (view.Theme, view.ThemeFamily, view.ThemeName);
}
