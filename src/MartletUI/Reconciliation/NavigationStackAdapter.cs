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
/// <para>
/// Every screen is kept (its scopes, nodes and controls); the screens below the top one are hidden and the views they
/// declare disappear (<see cref="CoveredScreens"/>). The stack draws nothing of its own, and fills the space that its
/// container gives it.
/// </para>
/// <para>
/// The screens receive the handle of the stack in their environment: an action below the stack acts on it
/// (<c>Navigation.Back()</c>). The node of the stack keeps the environment above it, so a stack nested in a screen
/// gives its own handle to its screens only.
/// </para>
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
        NavigationStackState state = node.Stack ??= new NavigationStackState();
        NavigationHandle handle = state.Update(view);
        ViewEnvironment screens = environment.ForContentOf(view) with { Navigation = handle };
        node.Children = reconciler.ReconcileScreens(node, state.Entries, view.Root, screens);
        stack.Back = node.Children.Count > 1 ? state.Back : null;
        stack.Handle = handle;
        stack.Show([.. node.Children.Select(screen => (screen.Slot, screen.Root))]);
    }

    /// <inheritdoc/>
    protected override (bool Width, bool Height) FlexOf(Node node, NavigationStackView view) => (true, true);
}
