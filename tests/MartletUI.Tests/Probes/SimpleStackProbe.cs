// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.State;
using MartletUI.Views;
using static MartletUI.Views.Ui;

namespace MartletUI.Tests.Probes;

/// <summary>
/// A navigation stack that keeps its path, below a counter: an item is drawn by a view, a string by a component created
/// once per entry.
/// </summary>
/// <param name="home">The root screen of the stack.</param>
/// <param name="more">The function that adds destinations to the stack, or <see langword="null"/>.</param>
public sealed partial class SimpleStackProbe(View home, Func<NavigationStackView, NavigationStackView>? more = null) : Component
{
    [State] public partial int Counter { get; set; }

    [State] public partial bool ShowsStack { get; set; } = true;

    public int BodyRuns { get; private set; }

    public int DraftsCreated { get; private set; }

    public override View Body
    {
        get
        {
            BodyRuns++;
            return VStack(Text($"Counter {Counter}"), ShowsStack ? Stack() : Text("No stack"));
        }
    }

    private NavigationStackView Stack()
    {
        NavigationStackView stack = NavigationStack(home)
            .Destination<Route.Item>(item => VStack(
                    Text($"Item {item.Name}"),
                    Button("Close item", () => Navigation.Back()))
                .NavigationTitle(item.Name))
            .Destination<string>(CreateDraft);
        return more is null ? stack : more(stack);
    }

    private DraftScreen CreateDraft(string name)
    {
        DraftsCreated++;
        return new DraftScreen(name);
    }
}
