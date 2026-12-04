// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Views;

namespace MartletUI.Tests;

/// <summary>
/// A child keeps its control when a sibling appears before it: identified by its key, by an identity it already has (a
/// component, a bound control, a list item without a key), otherwise by its type and its rank among the children of
/// that type.
/// </summary>
public class IdentityTests
{
    [AvaloniaFact]
    public void A_field_keeps_its_control_focus_and_caret_when_a_view_of_another_type_appears_before_it()
    {
        var probe = new ErrorFieldProbe();
        using var t = new MartletTestHost(probe);
        TextBox field = t.Field;
        t.Click(field);
        t.Type("abc");

        probe.HasError = true;
        t.Settle();

        Assert.True(t.HasText("Adresse invalide"));
        Assert.Same(field, t.Field);
        Assert.True(field.IsFocused);
        Assert.Equal(3, field.CaretIndex);
    }

    [AvaloniaFact]
    public void A_bound_field_keeps_its_control_and_focus_when_a_field_of_the_same_type_appears_before_it()
    {
        var probe = new CompanyFormProbe();
        using var t = new MartletTestHost(probe);
        TextBox email = t.Field;
        t.Click(email);
        t.Type("abc");

        probe.IsCompany = true;
        t.Settle();

        TextBox[] fields = [.. t.Controls.OfType<TextBox>()];
        Assert.Equal(2, fields.Length);
        Assert.Same(email, fields[1]);
        Assert.True(email.IsFocused);
        Assert.Equal("abc", email.Text);
    }

    [AvaloniaFact]
    public void Two_fields_bound_to_the_same_property_fall_back_to_their_rank()
    {
        var probe = new CompanyFormProbe(bindEmailTwice: true);
        using var t = new MartletTestHost(probe);

        Assert.Equal(2, t.Controls.OfType<TextBox>().Count());
        Assert.Empty(t.Errors);
    }

    [Fact]
    public void A_binding_to_a_property_needs_its_owner_and_its_name()
    {
        Assert.Throws<ArgumentNullException>(() => new Binding<int>(() => 0, _ => { }, null!, "Count"));
        Assert.Throws<ArgumentException>(() => new Binding<int>(() => 0, _ => { }, new object(), ""));
    }

    [AvaloniaFact]
    public void A_component_keeps_its_controls_when_a_component_of_the_same_type_appears_before_it()
    {
        var probe = new OptionalCounterProbe();
        using var t = new MartletTestHost(probe);
        Button increment = t.ButtonLabeled("b+");

        probe.ShowFirst = true;
        t.Settle();

        Assert.True(t.HasButton("a+"));
        Assert.Same(increment, t.ButtonLabeled("b+"));
    }

    [AvaloniaFact]
    public void Rows_with_the_same_value_fall_back_to_their_rank()
    {
        var letters = new StateList<string> { "x", "a", "a" };
        using var t = new MartletTestHost(new ViewProbe(() => Ui.VStack(Ui.ForEach(letters, Ui.Text))));
        TextBlock first = t.Texts.First(text => text.Text == "a");

        letters.RemoveAt(0);
        t.Settle();

        Assert.Equal(["a", "a"], TextsOf(t));
        Assert.Same(first, t.Texts.First(text => text.Text == "a"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void Structures_without_an_identifier_fall_back_to_their_rank()
    {
        PlainPoint[] points = [new(1), new(2)];
        using var t = new MartletTestHost(new ViewProbe(() => Ui.VStack(Ui.ForEach(points, point => Ui.Text($"x = {point.X}")))));

        Assert.Equal(["x = 1", "x = 2"], TextsOf(t));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_same_object_twice_falls_back_to_its_rank()
    {
        object shared = new();
        object[] items = [shared, shared];
        using var t = new MartletTestHost(new ViewProbe(() => Ui.VStack(Ui.ForEach(items, _ => Ui.Text("row")))));

        Assert.Equal(["row", "row"], TextsOf(t));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void A_row_of_a_keyed_group_keeps_its_control_when_the_rows_move()
    {
        var letters = new StateList<string> { "a", "b" };
        using var t = new MartletTestHost(new ViewProbe(() => Ui.VStack(Ui.ForEach(letters, Ui.Text).Key("letters"))));
        TextBlock b = t.TextShowing("b");

        letters.Move(1, 0);
        t.Settle();

        Assert.Equal(["b", "a"], TextsOf(t));
        Assert.Same(b, t.TextShowing("b"));
    }

    private static List<string?> TextsOf(MartletTestHost t) => [.. t.Texts.Select(text => text.Text)];
}
