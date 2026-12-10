// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MartletUI.Tests.Probes;
using MartletUI.Views;
using MartletUI.Widgets;
using TodoDemo.Tasks;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// A navigation stack draws its screens and nothing else; <c>NavigationBar</c> is a view that a screen adds when it wants
/// a title and a back button.
/// </summary>
public class NavigationBarTests
{
    // The bar and its separator.
    private const double BarHeight = 45;

    // The bounds of controls are compared to the pixel.
    private const int Pixels = 0;

    [AvaloniaFact]
    public void A_stack_draws_its_screens_and_nothing_else()
    {
        var probe = new TaskStackProbe();
        using var t = new MartletTestHost(probe);
        AssertScreenFillsStack(t);

        probe.Path.Add(new Todo("first"));
        t.Settle();

        AssertScreenFillsStack(t);
        Assert.DoesNotContain(t.Controls, control => control is Button);
    }

    [AvaloniaFact]
    public void A_bar_spans_the_top_of_its_screen()
    {
        using var t = new MartletTestHost(new ViewProbe(
            () => NavigationStack(VStack(NavigationBar("Tasks"), Text("Home")).Spacing(0))));

        Rect title = t.BoundsOf(t.TextShowing("Tasks"));
        Rect content = t.BoundsOf(t.TextShowing("Home"));
        // A divider is the only view here with a minimum height: the thickness of its line.
        Rect separator = t.BoundsOf(t.Controls.OfType<Border>().Single(border => border.MinHeight > 0));
        Assert.InRange(title.Center.Y, 0, BarHeight);
        Assert.Equal(BarHeight, content.Top, Pixels);
        Assert.Equal(BarHeight, separator.Bottom, Pixels);
        Assert.Equal(t.Window.Width, separator.Width, Pixels);
    }

    [AvaloniaFact]
    public void A_bar_without_a_back_label_has_no_back_button()
    {
        using var t = new MartletTestHost(new ViewProbe(() => NavigationStack(NavigationBar("Tasks"))));

        Assert.True(t.TextShowing("Tasks").IsEffectivelyVisible);
        Assert.DoesNotContain(t.Controls, control => control is Button);
    }

    [AvaloniaFact]
    public void The_back_button_goes_back_on_the_stack_of_its_screen()
    {
        // The bar of the outer screen shows above an inner stack that could go back too.
        using var t = new MartletTestHost(new ViewProbe(Outer), height: 600);
        t.ClickButton("Open project");
        t.ClickButton("Open item");

        t.ClickButton("‹ Projects");

        Assert.True(t.ButtonLabeled("Open project").IsEffectivelyVisible);
        Assert.False(t.HasButton("‹ Items"));
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_back_button_of_an_inner_screen_leaves_the_outer_one_open()
    {
        using var t = new MartletTestHost(new ViewProbe(Outer), height: 600);
        t.ClickButton("Open project");
        t.ClickButton("Open item");

        t.ClickButton("‹ Items");

        Assert.True(t.ButtonLabeled("Open item").IsEffectivelyVisible);
        Assert.True(t.ButtonLabeled("‹ Projects").IsEffectivelyVisible);
        Assert.Empty(t.Errors);
    }

    [Fact]
    public void A_bar_without_a_title_throws_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => NavigationBar(null!));

    // A stack whose screen has a bar and a stack of its own, whose screen has a bar too.
    private static NavigationStackView Outer() =>
        NavigationStack(NavigationLink("Open project", new Route.Project("p")))
            .Destination<Route.Project>(project => VStack(NavigationBar(project.Name, back: "Projects"), Inner()));

    private static NavigationStackView Inner() =>
        NavigationStack(NavigationLink("Open item", new Route.Item("i")))
            .Destination<Route.Item>(item => VStack(NavigationBar(item.Name, back: "Items")));

    private static void AssertScreenFillsStack(MartletTestHost t)
    {
        MartletNavigationStack stack = t.Controls.OfType<MartletNavigationStack>().Single();
        Assert.All(stack.Children, child => Assert.IsType<ScreenHost>(child));
        Assert.Equal(t.BoundsOf(stack), t.BoundsOf(stack.Children.Single(child => child.IsVisible)));
    }
}
