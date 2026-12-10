// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Displays <c>NavigationStack</c> with a <see cref="MartletNavigationStack"/>: the root, then one screen per item of its
/// path, the last one on top, below a bar that shows the title of that screen and a back button.
/// </summary>
/// <remarks>
/// <para>
/// Every screen is kept (its scopes, nodes and controls); the screens below the top one are hidden and the views they
/// declare disappear (<see cref="CoveredScreens"/>). The bar is the template of the stack: the view of
/// <c>Theme.NavigationBar</c>, built from the titles of the screens, which are read from their root views after they
/// are reconciled. The stack fills the space that its container gives it.
/// </para>
/// <para>
/// The screens and the bar receive the handle of the stack in their environment: an action below the stack acts on it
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
        bool canGoBack = node.Children.Count > 1;
        stack.Back = canGoBack ? state.Back : null;
        stack.Handle = handle;
        stack.Show([.. node.Children.Select(screen => (screen.Slot, screen.Root))], Bar(reconciler, node, state, screens, canGoBack));
    }

    /// <inheritdoc/>
    protected override (bool Width, bool Height) FlexOf(Node node, NavigationStackView view) => (true, true);

    // The bar shows when the screen on top has a title or when the stack can go back. Its back button is labeled with the
    // title of the screen below, or with the label of the theme. It is built in the environment of the screens, so that a
    // template of the theme that uses Navigation acts on this stack.
    private static Control? Bar(
        Reconciler reconciler, Node node, NavigationStackState stackState, ViewEnvironment screens, bool canGoBack)
    {
        string? title = node.Children[^1].View.ScreenTitle;
        if (title is null && !canGoBack)
        {
            node.Template = null;
            return null;
        }

        NavigationBarTheme theme = screens.Theme.NavigationBar;
        string? backTitle = canGoBack ? node.Children[^2].View.ScreenTitle ?? theme.BackLabel : null;
        var state = new NavigationBarState(title, backTitle, canGoBack, stackState.Back);
        return reconciler.RenderTemplate(node, NavigationBars.Build(state, theme), screens);
    }
}
