// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// Asynchronous actions that receive the token of the window, declared in a view builder block: a button that hides
/// itself, a menu item, a tap on a view and on a component, and actions that fail.
/// </summary>
public sealed partial class CancellationProbe : Component
{
    private readonly ChildProbe _child = new();

    [State] public partial bool ShowsWait { get; set; } = true;

    /// <summary>
    /// Gets the tokens received by the actions, in the order they started.
    /// </summary>
    public List<CancellationToken> Tokens { get; } = [];

    /// <summary>
    /// Gets the number of actions that ended.
    /// </summary>
    public int Ended { get; private set; }

    public override View Body => VStack(() =>
    {
        MenuBar(Menu("&Fichier", MenuItem("&Attendre", WaitAsync).Shortcut("Ctrl+W")));
        if (ShowsWait)
        {
            Button("Attendre", HideAndWaitAsync);
        }

        Text("Toucher").Padding(20).OnTap(WaitAsync);
        Show(_child.OnTap(WaitAsync).Padding(20));
        Button("Échouer", async _ =>
        {
            await Task.Yield();
            throw new InvalidOperationException("Failure with a token.");
        });
        Button("Expirer", async _ =>
        {
            await Task.Yield();
            throw new OperationCanceledException("Own timeout.");
        });
    });

    // The token is optional, as in most .NET methods: the method group still picks the overload with a token.
    private async Task WaitAsync(CancellationToken cancellation = default)
    {
        Tokens.Add(cancellation);
        try
        {
            await Task.Delay(Timeout.Infinite, cancellation);
        }
        finally
        {
            Ended++;
        }
    }

    // The button disappears while its action runs on.
    private Task HideAndWaitAsync(CancellationToken cancellation)
    {
        ShowsWait = false;
        return WaitAsync(cancellation);
    }
}
