// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A screen with a draft of its own, which records when it appears, disappears, and starts or cancels its task.
/// </summary>
/// <param name="id">The item of the path that the screen shows.</param>
/// <param name="prefix">A value read when the screen is created.</param>
/// <param name="log">The log of the stack.</param>
public sealed partial class EditorScreen(int id, string prefix, NavigationLog log) : Component
{
    public int Id { get; } = id;

    [State] public partial string Draft { get; set; } = "";

    public override View Body => VStack(
            Text($"Editor {prefix}{Id}"),
            TextField(Bind.Draft),
            Text($"Draft {Id}: {Draft}"))
        .OnAppear(() => log.Add($"appear {Id}"))
        .OnDisappear(() => log.Add($"disappear {Id}"))
        .Task(async cancellation =>
        {
            log.Add($"task {Id}");
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
            }
            finally
            {
                log.Add($"cancel {Id}");
            }
        });
}
