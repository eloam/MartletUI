// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Represents what a navigation stack keeps with its node: its handle, the path it keeps when the application gives
/// none, and the scope that reads its path.
/// </summary>
/// <remarks>
/// Created with the node of the stack and released with it: the path survives the updates of the view that declares the
/// stack and a hot reload, and a stack that a condition removes and shows again starts from its root.
/// </remarks>
internal sealed class NavigationStackState
{
    private NavigationPath<object>? _ownPath;
    private NavigationStackView? _entriesView;
    private object? _entriesPath;

    /// <summary>
    /// Gets the handle of the stack, given to its screens through their environment; the same object for the life of the
    /// node, so that the scopes below the stack keep their content when nothing else changed.
    /// </summary>
    public NavigationHandle? Handle { get; private set; }

    /// <summary>
    /// Gets the action that goes back, run by the host for the back keys and the back button of the mouse.
    /// </summary>
    public Action Back { get; private set; } = () => { };

    /// <summary>
    /// Gets the scope that reads the path and returns the screens of its items.
    /// </summary>
    public ScopeView Entries { get; private set; } = new(() => new GroupView([]));

    /// <summary>
    /// Takes the view of the stack: its path (the application's, else the one it keeps) and its destinations.
    /// </summary>
    /// <remarks>
    /// The scope of the entries is created again only for a new view of the stack (its destinations may read other
    /// values) or a new path: otherwise, an update beside the stack would compute its screens again.
    /// </remarks>
    /// <param name="view">The view of the stack.</param>
    /// <returns>The handle of the stack.</returns>
    public NavigationHandle Update(NavigationStackView view)
    {
        INavigationPath path = view.Path ?? (_ownPath ??= new NavigationPath<object>([]));
        if (Handle is null)
        {
            Handle = new NavigationHandle(path);
            Back = Handle.Back;
        }
        else
        {
            Handle.Path = path;
        }

        if (!ReferenceEquals(_entriesView, view) || !ReferenceEquals(_entriesPath, path.Source))
        {
            IReadOnlyList<NavigationDestination> destinations = view.Destinations;
            Entries = new ScopeView(() => path.Screens(destinations));
            _entriesView = view;
            _entriesPath = path.Source;
        }

        return Handle;
    }
}
