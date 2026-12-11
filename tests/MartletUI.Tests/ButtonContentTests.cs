// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;
using ButtonStyle = MartletUI.Primitives.ButtonStyle;
using LabelStyle = MartletUI.Primitives.LabelStyle;

namespace MartletUI.Tests;

/// <summary>
/// A button shows an icon before its text, or any view, in the colors of its style, as a button of SwiftUI.
/// </summary>
public class ButtonContentTests
{
    private const double WindowWidth = 400;

    private static readonly Primitives.Color s_ink = "#D00000";
    private static readonly Svg s_square = new("<svg viewBox='0 0 24 24'><rect width='24' height='24'/></svg>");

    [AvaloniaFact]
    public void A_button_shows_its_icon_then_its_text_in_the_color_of_its_style()
    {
        using MartletTestHost t = Show(() => Button("Delete", s_square).Style(ButtonStyle.Danger));

        Button button = t.ButtonLabeled("Delete");
        Rect icon = t.BoundsOf(IconOf(t));
        Rect text = t.BoundsOf(TextOf(t, "Delete"));
        Assert.Equal(icon.Right + Theme.Light.Icon.Spacing, text.Left);
        Assert.Equal(t.BoundsOf(button).Left + Theme.Light.Button.Padding.Left, icon.Left);
        Assert.Equal(t.BoundsOf(button).Center.Y, icon.Center.Y, tolerance: 1);
        Assert.Equal(Theme.Light.Palette.OnDanger, IconOf(t).Color);
        Assert.Equal(Theme.Light.Palette.OnDanger.ToAvaloniaColor(), TextOf(t, "Delete").Foreground.ColorOf());
        Assert.Equal(Theme.Light.Palette.Danger.ToAvaloniaColor(), button.Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_click_on_the_icon_runs_the_action()
    {
        int clicks = 0;
        using MartletTestHost t = Show(() => VStack(
            Button("a", s_square, () => clicks++),
            Button("b", s_square, () =>
            {
                clicks += 10;
                return Task.CompletedTask;
            }),
            Button("c", s_square, cancellation =>
            {
                clicks += cancellation.CanBeCanceled ? 100 : 0;
                return Task.CompletedTask;
            })));

        foreach (IconGlyph icon in t.Controls.OfType<IconGlyph>().ToList())
        {
            t.Click(icon);
        }

        Assert.Equal(111, clicks);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_button_shows_any_view()
    {
        int clicks = 0;
        using MartletTestHost t = Show(() => VStack(
            Button(Icon(s_square), () => clicks++),
            Button(Text("b"), () =>
            {
                clicks += 10;
                return Task.CompletedTask;
            }),
            Button(VStack(Text("Title"), Text("Subtitle")), cancellation =>
            {
                clicks += cancellation.CanBeCanceled ? 100 : 0;
                return Task.CompletedTask;
            })));

        t.Click(IconOf(t));
        t.Click(TextOf(t, "b"));
        t.Click(TextOf(t, "Subtitle"));

        Assert.Equal(111, clicks);
    }

    [AvaloniaFact]
    public void The_views_of_a_block_are_side_by_side_in_the_button()
    {
        int clicks = 0;
        using MartletTestHost t = Show(() => VStack(
            Button(() => { clicks++; }, () =>
            {
                Icon(s_square);
                Text("a");
            }),
            Button(
                async () =>
                {
                    await Task.CompletedTask;
                    clicks += 10;
                },
                () => { Text("b"); }),
            Button(
                async cancellation =>
                {
                    await Task.CompletedTask;
                    clicks += cancellation.CanBeCanceled ? 100 : 0;
                },
                () => { Text("c"); })));

        Assert.Equal(t.BoundsOf(IconOf(t)).Center.Y, t.BoundsOf(TextOf(t, "a")).Center.Y, tolerance: 1);
        Assert.True(t.BoundsOf(IconOf(t)).Right < t.BoundsOf(TextOf(t, "a")).Left);
        t.Click(TextOf(t, "a"));
        t.Click(TextOf(t, "b"));
        t.Click(TextOf(t, "c"));
        Assert.Equal(111, clicks);
    }

    [AvaloniaFact]
    public void The_view_of_a_button_takes_its_font_and_its_color_unless_it_has_its_own()
    {
        Theme look = Theme.Light.WithButton(button => button with { FontSize = 30, Bold = true });
        using var t = new MartletTestHost(
            new ViewProbe(() => VStack(
                Button(Text("a")).Foreground(s_ink),
                Button(Text("b").Foreground(s_ink).FontSize(10)))),
            themes: look);

        Assert.Equal(s_ink.ToAvaloniaColor(), TextOf(t, "a").Foreground.ColorOf());
        Assert.Equal(30, TextOf(t, "a").FontSize);
        Assert.Equal(look.Typography.BoldWeight, (int)TextOf(t, "a").FontWeight);
        Assert.Equal(s_ink.ToAvaloniaColor(), TextOf(t, "b").Foreground.ColorOf());
        Assert.Equal(10, TextOf(t, "b").FontSize);
    }

    [AvaloniaFact]
    public void The_view_of_a_button_stays_under_the_pointer()
    {
        using MartletTestHost t = Show(() => Button("Delete", s_square));
        IconGlyph icon = IconOf(t);
        Button button = t.ButtonLabeled("Delete");

        t.Hover(button);

        Theme light = Theme.Light;
        Assert.Same(icon, IconOf(t));
        Assert.Equal(
            light.Overlay(light.Palette.Accent, light.Button.Primary.HoverOverlay).ToAvaloniaColor(),
            button.Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_button_changes_its_view_and_goes_back_to_its_text()
    {
        bool icon = false;
        using var t = new MartletTestHost(new ViewProbe(() =>
            VStack(icon ? Button("Delete", s_square) : Button("Delete"))), WindowWidth);
        Button button = t.ButtonLabeled("Delete");
        Assert.Empty(t.Controls.OfType<IconGlyph>());

        SetIcon(true);
        Assert.Single(t.Controls.OfType<IconGlyph>());

        SetIcon(false);
        Assert.Empty(t.Controls.OfType<IconGlyph>());
        Assert.NotNull(TextOf(t, "Delete"));
        Assert.Same(button, t.ButtonLabeled("Delete"));

        void SetIcon(bool value)
        {
            icon = value;
            t.Host.Reload();
            t.Settle();
        }
    }

    [AvaloniaFact]
    public void A_component_in_a_button_follows_its_state()
    {
        var label = new LabelProbe();
        using MartletTestHost t = Show(() => Button(label, () => label.Count++));

        t.Click(TextOf(t, "Count 0"));

        Assert.NotNull(TextOf(t, "Count 1"));
        Assert.Equal(Theme.Light.Palette.OnAccent.ToAvaloniaColor(), TextOf(t, "Count 1").Foreground.ColorOf());
    }

    [AvaloniaFact]
    public void A_view_that_stretches_stretches_its_button()
    {
        using MartletTestHost t = Show(() => VStack(
            Button(HStack(Text("left"), Spacer(), Text("right"))),
            Button(Text("natural")),
            Button(Text("centered")).FillWidth()));

        Button[] buttons = [.. t.Controls.OfType<Button>()];
        Assert.Equal(WindowWidth, t.BoundsOf(buttons[0]).Width);
        Assert.Equal(
            WindowWidth - Theme.Light.Button.Padding.Right, t.BoundsOf(TextOf(t, "right")).Right, tolerance: 1);
        Assert.True(t.BoundsOf(buttons[1]).Width < WindowWidth / 2);
        Assert.Equal(WindowWidth, t.BoundsOf(buttons[2]).Width);
        Rect centered = t.BoundsOf(TextOf(t, "centered"));
        Assert.Equal(WindowWidth / 2, centered.Center.X, tolerance: 1);
        Assert.True(centered.Width < WindowWidth / 2);
    }

    [AvaloniaFact]
    public void A_template_places_the_view_of_the_button()
    {
        using MartletTestHost t = Show(() => VStack(
            Button("a", s_square).Template(state => HStack(Text("<"), state.Content, Text(state.Label + ">"))),
            Button("b").Template(state => HStack(state.Content, Text("!")))));

        Assert.True(t.BoundsOf(TextOf(t, "<")).Right < t.BoundsOf(IconOf(t)).Left);
        Assert.NotNull(TextOf(t, "a"));
        Assert.NotNull(TextOf(t, "a>"));
        Assert.NotNull(TextOf(t, "b"));

        // The template is recomputed under the pointer: it stays.
        t.Hover(t.ButtonLabeled("a"));
        Assert.NotNull(TextOf(t, "a>"));
    }

    [AvaloniaFact]
    public void A_button_is_named_by_its_text_for_assistive_technologies()
    {
        using MartletTestHost t = Show(() => VStack(
            Button("a"), Button("b", s_square), Button(Text("c")), Button(Icon(s_square))));

        Assert.Equal(["a", "b", "c", ""], t.Controls.OfType<Button>().Select(AutomationProperties.GetName));
    }

    [AvaloniaFact]
    public void A_button_shows_its_icon_alone_and_keeps_its_name()
    {
        LabelStyle style = LabelStyle.IconOnly;
        using var t = new MartletTestHost(new ViewProbe(() => VStack(Button("Delete", s_square).LabelStyle(style))));
        IconGlyph icon = IconOf(t);

        Assert.DoesNotContain(t.Controls.OfType<TextBlock>(), block => block.Text == "Delete");
        Assert.Equal(icon.Bounds.Width + Theme.Light.Button.Padding.Horizontal, t.ButtonLabeled("Delete").Bounds.Width);

        style = LabelStyle.TitleAndIcon;
        t.Host.Reload();
        t.Settle();
        Assert.Same(icon, IconOf(t));
        Assert.NotNull(TextOf(t, "Delete"));

        style = LabelStyle.TitleOnly;
        t.Host.Reload();
        t.Settle();
        Assert.Empty(t.Controls.OfType<IconGlyph>());
        Assert.NotNull(TextOf(t, "Delete"));
    }

    [AvaloniaFact]
    public void A_link_shows_any_view()
    {
        using MartletTestHost t = Show(() =>
            NavigationStack(NavigationLink(Label("Open", s_square), "item")).Destination<string>(value => Text(value)));

        t.Click(IconOf(t));

        Assert.True(t.HasText("item"));
    }

    [Fact]
    public void A_button_or_a_link_without_its_view_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Button((View)null!));
        Assert.Throws<ArgumentNullException>(() => NavigationLink((View)null!, "item"));
        Assert.Throws<ArgumentNullException>(() => NavigationLink(Text("a"), null!));
    }

    private static MartletTestHost Show(Func<View> view) => new(new ViewProbe(() => VStack(view())), WindowWidth);

    // The only text of the window, in a button or not.
    private static TextBlock TextOf(MartletTestHost t, string text) =>
        t.Controls.OfType<TextBlock>().Single(block => block.Text == text);

    private static IconGlyph IconOf(MartletTestHost t) => t.Controls.OfType<IconGlyph>().Single();
}
