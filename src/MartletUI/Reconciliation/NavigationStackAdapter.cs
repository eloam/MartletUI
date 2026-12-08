// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays <c>NavigationStack</c> with a <see cref="MartletNavigationStack"/>: the root, then one screen per item of its
/// path, the last one on top.
/// </summary>
/// <remarks>
/// Every screen is kept (its scopes, nodes and controls); the screens below the top one are hidden and the views they
/// declare disappear (<see cref="CoveredScreens"/>). The stack fills the space that its container gives it.
/// </remarks>
internal sealed class NavigationStackAdapter : ViewAdapter<NavigationStackView, MartletNavigationStack>
{
    /// <summary>
    /// The single instance of the adapter.
    /// </summary>
    public static readonly NavigationStackAdapter Instance = new();

    /// <inheritdoc/>
    protected override void Update(
        Reconciler reconciler, Node node, MartletNavigationStack stack, NavigationStackView view, ViewEnvironment environment)
    {
        node.Children = reconciler.ReconcileScreens(node, view, environment.ForContentOf(view));
        stack.Show([.. node.Children.Select(screen => (screen.Slot, screen.Root))]);
    }

    /// <inheritdoc/>
    protected override (bool Width, bool Height) FlexOf(Node node, NavigationStackView view) => (true, true);
}
