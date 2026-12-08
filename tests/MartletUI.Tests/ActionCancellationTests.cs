// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using MartletUI.Tests.Probes;
using MartletUI.Views;
using MartletUI.Widgets;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests;

/// <summary>
/// The token of an asynchronous action belongs to its window: it is cancelled when the window closes, not when the view
/// that started the action disappears, and the cancellation that follows is not an error.
/// </summary>
public class ActionCancellationTests
{
    [AvaloniaFact]
    public void The_token_of_an_action_is_cancelled_when_the_window_closes_and_the_cancellation_is_not_reported()
    {
        var probe = new CancellationProbe();
        var t = new MartletTestHost(probe);
        t.ClickButton("Attendre");
        CancellationToken token = Assert.Single(probe.Tokens);
        Assert.True(token.CanBeCanceled);
        Assert.False(token.IsCancellationRequested);

        t.Dispose();
        Dispatcher.UIThread.RunJobs();

        Assert.True(token.IsCancellationRequested);
        Assert.Equal(1, probe.Ended);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void The_token_is_not_cancelled_when_the_view_that_started_the_action_disappears()
    {
        var probe = new CancellationProbe();
        using var t = new MartletTestHost(probe);

        t.ClickButton("Attendre");
        t.Settle();

        Assert.False(t.HasButton("Attendre"));
        Assert.False(Assert.Single(probe.Tokens).IsCancellationRequested);
        Assert.Equal(0, probe.Ended);
    }

    [AvaloniaFact]
    public void A_menu_item_and_a_tap_on_a_view_or_a_component_receive_the_token_of_the_window()
    {
        var probe = new CancellationProbe();
        var t = new MartletTestHost(probe);

        t.Press(Key.W, PhysicalKey.W, MartletTestHost.Command);
        Surface text = Assert.IsType<Surface>(t.TextShowing("Toucher").Parent);
        t.ClickAt(t.BoundsOf(text).TopLeft + new Vector(2, 2));
        // In the padding of the component, outside its button.
        Rect child = t.BoundsOf(t.ButtonLabeled("enfant 0"));
        t.ClickAt(new Point(child.X - 2, child.Center.Y));

        Assert.Equal(3, probe.Tokens.Count);
        Assert.All(probe.Tokens, token => Assert.True(token.CanBeCanceled));
        Assert.Single(probe.Tokens.Distinct());
        Assert.True(t.HasButton("enfant 0"));

        t.Dispose();
        Dispatcher.UIThread.RunJobs();

        Assert.True(probe.Tokens[0].IsCancellationRequested);
        Assert.Equal(3, probe.Ended);
        Assert.Empty(t.Errors);
    }

    [AvaloniaFact]
    public void An_error_of_an_action_with_a_token_is_reported_even_a_cancellation_of_its_own()
    {
        using var t = new MartletTestHost(new CancellationProbe());

        t.ClickButton("Échouer");
        t.ClickButton("Expirer");
        t.Settle();

        Assert.Equal(["Failure with a token.", "Own timeout."], t.Errors.Select(error => error.Message));
    }

    [Fact]
    public void Outside_an_action_the_token_is_none()
    {
        CancellationToken? received = null;
        View view = Text("ligne").OnTap(cancellation =>
        {
            received = cancellation;
            return Task.CompletedTask;
        });

        view.TapAction!();

        Assert.Equal(CancellationToken.None, received);
    }
}
