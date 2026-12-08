// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// Asynchronous actions that never end: one ignores its token, the other takes none.
/// </summary>
public sealed class OngoingActionProbe : Component
{
    /// <summary>
    /// Gets the gate that the actions wait for, never opened.
    /// </summary>
    public TaskCompletionSource Gate { get; } = new();

    /// <summary>
    /// Gets the number of actions still running.
    /// </summary>
    public int Running { get; private set; }

    public override View Body =>
        VStack(
            Button("Avec jeton", async _ => await RunAsync()),
            Button("Sans jeton", RunAsync));

    private async Task RunAsync()
    {
        Running++;
        await Gate.Task;
        Running--;
    }
}
