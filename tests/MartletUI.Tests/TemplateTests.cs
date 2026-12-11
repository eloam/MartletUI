// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MartletUI.Panels;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Tests;

/// <summary>
/// Control templates (<c>.Template(…)</c> or the template of the theme): the control keeps its behavior, its look is
/// the view of the template, recomputed when its state changes; the editing area of a field sits on <c>field.Editor</c>.
/// </summary>
public class TemplateTests
{
    private static MartletTestHost Show(TemplateProbe probe) => new(probe, themes: TemplateProbe.Look);

    /// <summary>
    /// Returns a text displayed anywhere, including inside a control, where the view of a template lives.
    /// </summary>
    private static TextBlock? Shown(MartletTestHost t, string text) => t.Controls.OfType<TextBlock>().SingleOrDefault(b => b.Text == text);

    [AvaloniaFact]
    public void A_button_shows_its_template_and_keeps_its_click()
    {
        var probe = new TemplateProbe();
        using MartletTestHost t = Show(probe);
        MartletButton button = t.Controls.OfType<MartletButton>().Single();
        TextBlock? look = Shown(t, "[OK 0]");
        Assert.NotNull(look);

        t.Click(button);

        Assert.Equal(1, probe.Clicks);
        // Same control, new value: the pointer stayed over it.
        Assert.Same(look, Shown(t, "<OK>"));
    }

    [AvaloniaFact]
    public void A_template_is_recomputed_when_the_control_state_changes()
    {
        using MartletTestHost t = Show(new TemplateProbe());

        t.Hover(t.Controls.OfType<MartletButton>().Single());

        Assert.NotNull(Shown(t, "<OK>"));
    }

    [AvaloniaFact]
    public void A_template_gains_a_background_under_the_pointer_and_loses_it()
    {
        using var t = new MartletTestHost(new ViewProbe(() => Views.Ui.VStack(
            Views.Ui.Button("OK").Template(b => b.Hovered
                ? Views.Ui.Text("over").Background(ColorRole.Accent).Padding(4)
                : Views.Ui.Text("out")))));

        t.Hover(t.ButtonLabeled("OK"));
        Assert.NotNull(Shown(t, "over"));

        t.Window.MouseMove(new Point(390, 290));
        t.Settle();
        Assert.NotNull(Shown(t, "out"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_view_of_a_control_gains_a_background_and_loses_it(bool templated)
    {
        var decorated = new LabelProbe();
        using var t = new MartletTestHost(new ViewProbe(() =>
        {
            View text = decorated.Count == 1
                ? Views.Ui.Text("decorated").Background(ColorRole.Accent)
                : Views.Ui.Text("plain");
            return Views.Ui.VStack(templated
                ? Views.Ui.Checkbox(false).Template(_ => text)
                : Views.Ui.Button(text, () => { }));
        }));

        decorated.Count = 1;
        t.Settle();
        Assert.NotNull(Shown(t, "decorated"));

        decorated.Count = 2;
        t.Settle();
        Assert.NotNull(Shown(t, "plain"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_component_shown_by_a_template_under_the_pointer_appears_follows_its_state_and_disappears()
    {
        var probe = new AppearProbe();
        var other = new LabelProbe();
        using var t = new MartletTestHost(new ViewProbe(() => Views.Ui.VStack(
            other,
            Views.Ui.Button("OK").Template(b => b.Hovered ? Views.Ui.VStack(probe) : Views.Ui.Text("out")))));

        t.Hover(t.ButtonLabeled("OK"));
        Assert.NotNull(Shown(t, "Compte 0"));
        Assert.Equal(1, probe.Appeared);

        probe.Count = 1;
        t.Settle();
        Assert.NotNull(Shown(t, "Compte 1"));

        // An update of the window beside the button.
        other.Count = 1;
        t.Settle();
        probe.Count = 2;
        t.Settle();
        Assert.NotNull(Shown(t, "Compte 2"));
        Assert.Equal((1, 0), (probe.Appeared, probe.Disappeared));

        t.Window.MouseMove(new Point(390, 290));
        t.Settle();
        Assert.NotNull(Shown(t, "out"));
        Assert.Equal((1, 1), (probe.Appeared, probe.Disappeared));
    }

    [AvaloniaFact]
    public void A_button_that_takes_a_template_drops_the_color_of_its_style()
    {
        var templated = new LabelProbe();
        using var t = new MartletTestHost(new ViewProbe(() => Views.Ui.VStack(templated.Count == 0
            ? Views.Ui.Button("OK")
            : Views.Ui.Button("OK").Template(_ => Views.Ui.Text("look")))));

        templated.Count = 1;
        t.Settle();

        Assert.False(t.ButtonLabeled("OK").IsSet(Avalonia.Controls.Primitives.TemplatedControl.ForegroundProperty));
    }

    [AvaloniaFact]
    public void A_checkbox_template_replaces_the_drawn_box_and_follows_the_state()
    {
        var probe = new TemplateProbe();
        using MartletTestHost t = Show(probe);
        MartletCheckBox box = t.Controls.OfType<MartletCheckBox>().Single();
        Assert.False(t.Controls.OfType<CheckGlyph>().Single().IsVisible);

        t.Click(box);

        Assert.True(probe.Done);
        Assert.NotNull(Shown(t, "[x] fait"));
    }

    [AvaloniaFact]
    public void The_editing_area_of_a_templated_field_sits_on_its_editor_slot()
    {
        var probe = new TemplateProbe();
        using MartletTestHost t = Show(probe);
        EditorSlot slot = t.Controls.OfType<EditorSlot>().Single();
        TextPresenter text = t.Controls.OfType<TextPresenter>().Single();

        Assert.Equal(t.BoundsOf(slot).TopLeft, t.BoundsOf(text.FindAncestorOfType<ScrollViewer>()!).TopLeft);

        t.Click(t.Field);
        t.Type("souligné");
        Assert.Equal("souligné", probe.Draft);
        Border line = t.Controls.OfType<Border>().Single(b => b.Parent is FlexStack && b.FindAncestorOfType<TextBox>() is not null);
        // The template sees the focus.
        Assert.Equal(TemplateProbe.Look.Palette.Accent.ToAvaloniaColor(), line.Background.ColorOf());
    }

    [AvaloniaFact]
    public void A_template_defines_the_size_of_its_control()
    {
        using var t = new MartletTestHost(new ViewProbe(() =>
            Views.Ui.VStack(Views.Ui.Button("OK").Template(_ => Views.Ui.Box().Size(120, 44)))));

        Assert.Equal(new Size(120, 44), t.Controls.OfType<MartletButton>().Single().Bounds.Size);
    }

    [AvaloniaTheory]
    [InlineData("button")]
    [InlineData("checkbox")]
    [InlineData("field")]
    [InlineData("toolbar")]
    public void The_modifiers_of_a_control_go_around_its_template(string control)
    {
        Theme look = Theme.Light
            .WithButton(b => b with { Template = _ => Look() })
            .WithCheckbox(c => c with { Template = _ => Look() })
            .WithTextField(f => f with { Template = _ => Look() })
            .WithToolbar(b => b with { Template = _ => Look() });
        View view = control switch
        {
            "button" => Dressed(Views.Ui.Button("OK")),
            "checkbox" => Dressed(Views.Ui.Checkbox(false, onChange: null)),
            "field" => Dressed(Views.Ui.TextField("", onChange: null)),
            _ => Dressed(Views.Ui.Toolbar(Views.Ui.Button("a"))),
        };
        using var t = new MartletTestHost(new ViewProbe(() => Views.Ui.VStack(view)), themes: look);

        Surface around = t.Controls.OfType<Surface>().First();
        Surface template = t.Controls.OfType<Surface>().Last();
        Assert.Equal(TemplateProbe.Look.Palette.Accent.ToAvaloniaColor(), around.Background.ColorOf());
        Assert.Equal(new Avalonia.Thickness(2), around.BorderThickness);
        Assert.Equal(new CornerRadius(6), around.CornerRadius);

        // The height, since a toolbar also takes the whole width.
        Rect inside = t.BoundsOf(around).Deflate(10 + 2);
        Assert.Equal((inside.Top, inside.Bottom), (t.BoundsOf(template).Top, t.BoundsOf(template).Bottom));
        Assert.Equal(40, inside.Height);

        static View Look() => Views.Ui.Box().Size(120, 40).Background(ColorRole.Surface);

        static View Dressed(View view) =>
            view.Background(ColorRole.Accent).Border(ColorRole.Danger, 2).Radius(6).Padding(10);
    }

    [AvaloniaFact]
    public void A_button_draws_its_modifiers_again_when_its_template_goes()
    {
        var probe = new LabelProbe();
        using var t = new MartletTestHost(new ViewProbe(() =>
        {
            ButtonView button = Views.Ui.Button("OK").Background(ColorRole.Danger).Padding(10);
            return Views.Ui.VStack(probe.Count == 0 ? button.Template(_ => Views.Ui.Text("look")) : button);
        }));
        Button before = t.ButtonLabeled("OK");
        Assert.Single(t.Controls.OfType<Surface>());

        probe.Count = 1;
        t.Settle();

        Assert.Same(before, t.ButtonLabeled("OK"));
        Assert.Empty(t.Controls.OfType<Surface>());
        Assert.Equal(Theme.Light.Palette.Danger.ToAvaloniaColor(), before.Background.ColorOf());
        Assert.Equal(new Avalonia.Thickness(10), before.Padding);
    }

    [AvaloniaFact]
    public void A_template_on_the_view_wins_over_the_theme()
    {
        Theme look = TemplateProbe.Look.WithButton(b => b with { Template = s => Views.Ui.Text($"thème {s.Label}") });
        using var t = new MartletTestHost(new ViewProbe(() => Views.Ui.VStack(
            Views.Ui.Button("A"),
            Views.Ui.Button("B").Template(s => Views.Ui.Text($"vue {s.Label}")))), themes: look);

        Assert.NotNull(Shown(t, "thème A"));
        Assert.NotNull(Shown(t, "vue B"));
        Assert.Null(Shown(t, "thème B"));
    }
}
