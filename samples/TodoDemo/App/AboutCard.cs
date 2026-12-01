// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.App;

/// <summary>
/// Represents the About card, with a clock that counts the seconds while the card is open.
/// </summary>
/// <param name="shown">The binding that shows the card; the Close button sets it to <see langword="false"/>.</param>
public sealed partial class AboutCard(Binding<bool> shown) : Component
{
    // The tick of the clock.
    private static readonly TimeSpan s_clockInterval = TimeSpan.FromSeconds(1);

    /// <inheritdoc/>
    public override View Body =>
        Card(
            Text("About").Font(TextStyle.Headline),
            Text("Views and state in C#, rendered by Avalonia's controls.").Foreground(ColorRole.TextMuted),
            // Observed on its own, re-evaluated alone every second. The clock starts when the card opens, and its task is
            // cancelled when the card closes: nothing is left running.
            Observe(() => Text($"Open for {Seconds} s").Foreground(ColorRole.TextMuted))
                .OnAppear(() => Seconds = 0)
                .Task(async cancellation =>
                {
                    using var timer = new PeriodicTimer(s_clockInterval);
                    while (await timer.WaitForNextTickAsync(cancellation))
                        Seconds++;
                }),
            HStack(Spacer(), Button("Close", () => shown.Set(false)).Style(ButtonStyle.Secondary)));

    [State] private partial int Seconds { get; set; }
}
