// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using MartletUI.State;
using MartletUI.Tests.Probes;
using MartletUI.Theming;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// While errors are shown in the window (in Debug by default), a view whose code throws shows its error in its place.
/// </summary>
public class ShownErrorTests
{
    private const string Message = "The view failed.";

    private readonly CounterProbe _failing = new();
    private readonly CounterProbe _other = new();

    private bool Fails => _failing.Count == 1;

    [AvaloniaFact]
    public void A_view_that_throws_shows_its_exception_and_the_line_that_threw_it()
    {
        using MartletTestHost t = Host(new ViewProbe(() => VStack(Bad(), Text($"other {_other.Count}"))));

        _failing.Count = 1;
        _other.Count = 1;
        t.Settle();

        List<string?> texts = AllTexts(t);
        Assert.Equal("InvalidOperationException", texts[0]);
        Assert.Equal(Message, texts[1]);
        Assert.StartsWith("ShownErrorTests.cs, line ", texts[2], StringComparison.Ordinal);
        Assert.Equal("other 1", texts[3]);
        Assert.Single(t.Errors);
    }

    [AvaloniaFact]
    public void The_error_goes_away_when_the_state_it_read_changes()
    {
        using MartletTestHost t = Host(Bad());
        _failing.Count = 1;
        t.Settle();

        _failing.Count = 2;
        t.Settle();

        Assert.Equal(["value 2"], AllTexts(t));
    }

    [AvaloniaFact]
    public void A_content_that_cannot_be_displayed_shows_its_error()
    {
        var items = new StateList<string> { "a", "b" };
        using MartletTestHost t = Host(new ViewProbe(() => VStack(ForEach(items, item => Text(item), item => item))));

        items.Add("a");
        t.Settle();

        Assert.Equal("InvalidOperationException", AllTexts(t)[0]);
        Assert.Contains("the key 'a'", AllTexts(t)[1], StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void A_root_that_throws_when_the_window_opens_shows_its_error()
    {
        _failing.Count = 1;
        using var t = new MartletTestHost(Bad(), showErrors: true);

        Assert.Equal("InvalidOperationException", AllTexts(t)[0]);
    }

    [AvaloniaFact]
    public void The_error_takes_its_look_from_the_theme()
    {
        Theme theme = Theme.Light.WithError(error => error with { Title = "#00AA00", BorderWidth = 3 });
        using MartletTestHost t = Host(Bad(), new Themes(theme));

        _failing.Count = 1;
        t.Settle();

        TextBlock title = t.Controls.OfType<TextBlock>().First();
        Assert.Equal(Avalonia.Media.Color.Parse("#00AA00"), title.Foreground.ColorOf());
        Assert.Contains(t.Controls.OfType<Border>(), border => border.BorderThickness == new Avalonia.Thickness(3));
    }

    [AvaloniaFact]
    public void Errors_are_hidden_by_default_in_the_window_of_a_test()
    {
        using var t = new MartletTestHost(Bad());

        _failing.Count = 1;
        t.Settle();

        Assert.Equal(["value 0"], AllTexts(t));
    }

    [Fact]
    public void Errors_are_shown_by_default_in_an_application_built_in_Debug()
    {
#if DEBUG
        Assert.True(new MartletAppBuilder().ShowErrors);
#else
        Assert.False(new MartletAppBuilder().ShowErrors);
#endif
    }

    private static MartletTestHost Host(Component root, Themes? themes = null) => new(root, themes: themes, showErrors: true);

    // Every text of the window, those of the error included.
    private static List<string?> AllTexts(MartletTestHost t) =>
        [.. t.Window.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text)];

    private ViewProbe Bad() => new(() => Fails ? throw new InvalidOperationException(Message) : Text($"value {_failing.Count}"));
}
