// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using MartletUI.State;
using MartletUI.Theming;
using MartletUI.Views;
using MartletUI.Widgets;

namespace MartletUI.Reconciliation;

/// <summary>
/// Applies a tree of views (immutable records) to a tree of Avalonia controls that it keeps from one update to the next.
/// </summary>
/// <remarks>
/// <para>
/// A control is reused as long as its view keeps the same place (<see cref="ChildSlots"/>) and the same kind of control:
/// only its properties change, so it keeps its focus, hover and selection. Each scope (component, view method called in
/// a block, <c>ForEach</c> item, <c>Observe</c> block) is re-evaluated only when some state it read changed; otherwise
/// its controls stay as they are.
/// </para>
/// <para>
/// An exception stays in the innermost scope that it crosses: it is reported to the host, the scope keeps its previous
/// content (or shows nothing), and the rest of the tree is updated.
/// </para>
/// <para>
/// The reconciler walks the views and the scopes; the rest is delegated: one adapter per type of view
/// (<see cref="ViewAdapter"/>), the decorations (<see cref="Decorations"/>), the size and flexibility
/// (<see cref="Placement"/>), the lifecycles (<see cref="LifecycleTracker"/>), the moves of controls
/// (<see cref="ControlTree"/>), the rows of the lists (<see cref="RowRoots"/>) and the covered screens of the navigation
/// stacks (<see cref="CoveredScreens"/>).
/// </para>
/// <para>
/// The rows of a list are built only while Avalonia realizes them: each realized row is a root of its own, built when
/// Avalonia realizes it during its layout, then visited at every update, after the tree.
/// </para>
/// </remarks>
/// <param name="host">The host that displays the tree.</param>
/// <param name="run">The function that runs the action of a control, with the navigation stack above the control, then
/// updates the interface.</param>
internal sealed class Reconciler(IScopeHost host, Action<Action?, NavigationHandle?> run) : IRowRealizer
{
    /// <summary>
    /// The number of no update: updates are numbered from 1.
    /// </summary>
    public const int NeverVisited = 0;

    /// <summary>
    /// The suffix of the path of the content of a scope, below the path of the scope.
    /// </summary>
    public const string ScopeContentSuffix = ".";

    /// <summary>
    /// The suffix of the path of the view of a template, below the path of its control.
    /// </summary>
    public const string TemplateSuffix = "~";

    // The path of the root view.
    private const string RootId = "r";

    // The suffix of the path of the scope that reads the path of a navigation stack, below the path of the stack; its
    // screens are the children of the stack ("/k…", "/o…", "/t…").
    private const string ScreensScopeSuffix = "/screens";

    // The content of a scope that cannot display anything.
    private static readonly GroupView s_nothing = new([]);

    private readonly IScopeHost _host = host;
    private readonly Action<Action?, NavigationHandle?> _run = run;
    private readonly LifecycleTracker _lifecycles = new(host, run);
    private readonly Dictionary<string, Scope> _scopes = [];
    private readonly Dictionary<Scope, IReadOnlyList<Node>> _content = [];
    private readonly Stack<List<Scope>> _collectors = new();
    private readonly Stack<Scope> _owners = new();
    private readonly RowRoots _rows = new();
    private readonly CoveredScreens _covered = new();

    // The number of scopes that show each component: a component that moves is in two scopes until the old one is
    // released.
    private readonly Dictionary<Component, int> _displays = new(ReferenceEqualityComparer.Instance);
    private Node? _root;

    // The component that declares the list of the row being reconciled: a row is a root, out of the scopes of its list.
    private Component? _rowComponent;
    private int _pass;
    private int _depth;
    private int _evaluated;
    private int _reused;
    private bool _updating;
    private long _scopeVisits;

    /// <summary>
    /// Gets the outcome of the last update: scopes re-evaluated, scopes kept, total.
    /// </summary>
    public UpdateStats LastStats { get; private set; }

    /// <summary>
    /// Gets or sets the node of the menu bar displayed in the window, whose shortcuts the host handles, or
    /// <see langword="null"/> if there is none.
    /// </summary>
    public Node? MenuBar { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a view whose code throws shows its error in its place, instead of its
    /// previous content.
    /// </summary>
    public bool ShowErrors { get; set; }

    /// <summary>
    /// Gets the theme of the root view at the last update, which gives the window its background.
    /// </summary>
    public Theme? RootTheme => _root?.Environment.Theme;

    /// <summary>
    /// Gets the zoom that the root view declared at the last update (<c>.Zoom(…)</c>), which zooms the window, or
    /// <see langword="null"/>.
    /// </summary>
    public ZoomSetting? RootZoom => _root?.View.ZoomSetting;

    // The number of scopes, lists and lifecycles visited so far: it changes when a view contains one of them.
    private long Visits => _scopeVisits + _rows.Visits + _lifecycles.Visits;

    /// <summary>
    /// Sets properties on the control of a node, so that the events they raise (text, check state) are known to come from
    /// the view and do not go back to the state.
    /// </summary>
    /// <remarks>
    /// This is also how a controlled control (field, checkbox) takes back the value of its view after its action, when the
    /// state did not follow (no action, rejected input): no scope is re-evaluated then.
    /// </remarks>
    /// <param name="node">The node whose control is updated.</param>
    /// <param name="set">The function that sets the properties.</param>
    public static void Apply(Node node, Action set)
    {
        node.Applying = true;
        try
        {
            set();
        }
        finally
        {
            node.Applying = false;
        }
    }

    /// <summary>
    /// Runs an action that belongs to no control (a scroll position, a zoom written back), then updates the interface.
    /// </summary>
    /// <remarks>
    /// <c>Navigation</c> in such an action acts on the stack that the back keys use.
    /// </remarks>
    /// <param name="action">The action, or <see langword="null"/>.</param>
    public void Run(Action? action) => _run(action, null);

    /// <summary>
    /// Runs the action of a control (a click), then updates the interface.
    /// </summary>
    /// <remarks>
    /// The action acts on the navigation stack above the control (<c>Navigation.Back()</c>), read from the environment of
    /// its node when it runs; outside any stack, on the stack that the back keys use.
    /// </remarks>
    /// <param name="action">The action, or <see langword="null"/>.</param>
    /// <param name="node">The node of the control.</param>
    public void Run(Action? action, Node node) => _run(action, node.Environment.Navigation);

    /// <summary>
    /// Reports an exception thrown by the code of the application, outside its actions.
    /// </summary>
    /// <param name="error">The exception.</param>
    public void Report(Exception error) => _host.Report(error);

    /// <summary>
    /// Applies the root view.
    /// </summary>
    /// <param name="root">The root view.</param>
    /// <param name="themes">The theme catalog.</param>
    /// <returns>The control to place in the window.</returns>
    public Control Update(View root, Themes themes)
    {
        _pass++;
        _evaluated = 0;
        _reused = 0;
        _depth = 0;
        _updating = true;
        try
        {
            _root = Reconcile(_root, root, ViewEnvironment.Root(themes), RootId);
            ReconcileRows();
        }
        finally
        {
            _updating = false;
        }

        // The scopes that left the tree unsubscribe from their state.
        foreach (Scope gone in _scopes.Values.Where(s => s.LastVisit != _pass).ToList())
        {
            Release(gone);
            _scopes.Remove(gone.Id);
        }

        _lifecycles.Sweep(_pass, IsKept, lifecycle => _covered.Covers(lifecycle.Node.Id));
        LastStats = new UpdateStats(_evaluated, _reused, _scopes.Count);
        return _root.Root;
    }

    /// <summary>
    /// Releases every scope when the window closes, and runs the <c>OnDisappear</c> actions of the views that appeared;
    /// the next update starts from scratch.
    /// </summary>
    public void Release()
    {
        _lifecycles.Release();
        _rows.Clear();
        _covered.Clear();
        foreach (Scope scope in _scopes.Values)
        {
            Release(scope);
        }

        _scopes.Clear();
        _root = null;
    }

    /// <summary>
    /// Marks every scope for re-evaluation at the next update, after a hot reload.
    /// </summary>
    /// <remarks>
    /// A scope built once (the screen of a navigation entry that creates a component) is not built again: the
    /// component would lose its state. The scope of the component is re-evaluated instead.
    /// </remarks>
    public void MarkAllDirty()
    {
        foreach (Scope scope in _scopes.Values.Where(scope => scope.LastView is not { BuildsOnce: true }))
        {
            scope.MarkDirty();
        }
    }

    /// <summary>
    /// Applies a view at a path, reusing the node that held it when it fits.
    /// </summary>
    /// <param name="existing">The node that held the path, or <see langword="null"/>.</param>
    /// <param name="view">The view to apply.</param>
    /// <param name="environment">The environment inherited from the parent.</param>
    /// <param name="id">The path of the view.</param>
    /// <returns>The node of the view.</returns>
    public Node Reconcile(Node? existing, View view, ViewEnvironment environment, string id)
    {
        if (view is ScopeView scope)
        {
            return scope.ModifierWrapper() is { } wrapper
                ? Reconcile(existing, wrapper, environment, id)
                : ReconcileScope(scope, environment, id);
        }

        // A group that no container unfolded (alone, as the content of a component or a row) stacks its children
        // vertically. Its modifiers go to each child, as in a container; its key identifies the stack, and its zoom is
        // that of the stack, which zooms the window once when the group is the root view.
        if (view is GroupView group)
        {
            view = Ui.VStack([.. Ui.Unfold(group with { ZoomSetting = null })]) with
            {
                Key = group.Key,
                ZoomSetting = group.ZoomSetting,
            };
        }

        environment = environment.Enter(view);
        var adapter = ViewAdapter.For(view);
        Node node = existing is not null && existing.Adapter == adapter && existing.Id == id && adapter.CanReuse(existing, view)
            ? existing
            : new Node(id, adapter, view, n => adapter.Create(this, n));
        node.View = view;
        node.Environment = environment;
        if (view.ZoomSetting is not null && !IsRootPlace(id))
        {
            ReportMisplacedZoom(node);
        }

        node.Scope = _owners.TryPeek(out Scope? owner) ? owner : null;
        _lifecycles.Track(node, view, node.Scope, _pass, _depth);
        _depth++;
        Apply(node, () => adapter.Update(this, node, view, environment));
        _depth--;
        Decorations.Decorate(node, view, environment.Theme, Run);
        Placement.Place(node, view);
        return node;
    }

    /// <summary>
    /// Applies the view produced by the template of a control (its look, recomputed when its state changes), as a
    /// subtree of the control, in the environment of the control (its theme, font and color), reusing the controls of
    /// the previous version.
    /// </summary>
    /// <param name="owner">The node of the templated control.</param>
    /// <param name="template">The view produced by the template.</param>
    /// <returns>The control to display in the templated control.</returns>
    public Control RenderTemplate(Node owner, View template) =>
        RenderTemplate(owner, template, owner.Environment.ForContentOf(owner.View));

    /// <summary>
    /// Applies the view produced by the template of a control in a given environment, such as the view of a button, in
    /// the color of its style.
    /// </summary>
    /// <param name="owner">The node of the templated control.</param>
    /// <param name="template">The view produced by the template.</param>
    /// <param name="environment">The environment of the view of the template.</param>
    /// <returns>The control to display in the templated control.</returns>
    public Control RenderTemplate(Node owner, View template, ViewEnvironment environment)
    {
        // Outside an update, when the pointer or the focus changes the template, the scope of the control is not on the
        // stack yet.
        bool updating = owner.Applying;
        Scope? scope = updating ? null : owner.Scope;
        if (scope is not null)
        {
            _owners.Push(scope);
        }

        long visits = Visits;
        try
        {
            owner.Template = Reconcile(owner.Template, template, environment, owner.Id + TemplateSuffix);
        }
        finally
        {
            if (scope is not null)
            {
                _owners.Pop();
            }
        }

        bool live = Visits != visits;
        if (!updating && (live || owner.HasLiveTemplate))
        {
            RequestUpdateOf(owner);
        }

        owner.HasLiveTemplate = live;
        return owner.Template.Root;
    }

    /// <summary>
    /// Applies the children of a container: each one reuses the node that held its place (see <see cref="ChildSlots"/>),
    /// which keeps its control, focus and hover when a sibling appears, disappears or moves.
    /// </summary>
    /// <param name="parent">The node of the container.</param>
    /// <param name="children">The child views.</param>
    /// <param name="environment">The environment of the container.</param>
    /// <returns>The nodes of the children, in order.</returns>
    /// <exception cref="InvalidOperationException">Two children have the same key.</exception>
    public IReadOnlyList<Node> ReconcileChildren(Node parent, IReadOnlyList<View> children, ViewEnvironment environment)
    {
        var previous = new Dictionary<string, Node>(parent.Children.Count);
        foreach (Node child in parent.Children)
        {
            previous.TryAdd(child.Slot, child);
        }

        var slots = new ChildSlots(parent.Id);
        var result = new List<Node>(children.Count);
        foreach (View view in children)
        {
            string slot = slots.Of(view);
            if (view is ScopeView scope)
            {
                result.AddRange(ReconcileFragment(scope, environment, slot));
            }
            else
            {
                result.Add(ReconcileAt(previous, view, environment, slot));
            }
        }

        parent.Children = result;
        return result;
    }

    /// <summary>
    /// Applies the children of a list: each one is a row, which Avalonia realizes when it comes into view.
    /// </summary>
    /// <remarks>
    /// The rows that Avalonia realized are applied after the tree, with their new views.
    /// </remarks>
    /// <param name="list">The node of the list.</param>
    /// <param name="children">The children of the list.</param>
    /// <returns>The rows of the list, for Avalonia.</returns>
    /// <exception cref="InvalidOperationException">Two rows have the same key.</exception>
    public RowCollection UpdateRows(Node list, IReadOnlyList<View> children)
    {
        RowCollection rows = _rows.Visit(list, _owners.TryPeek(out Scope? owner) ? owner : null, _pass);
        rows.Component = CurrentComponent();
        rows.Update(children);
        return rows;
    }

    /// <summary>
    /// Applies the screens of a navigation stack: the root, then the screens of the items of its path, each at its own
    /// place among the children of the stack.
    /// </summary>
    /// <remarks>
    /// The path is read in a scope of its own, below the stack: pushing a screen re-evaluates that scope, not the view that
    /// declares the stack. The screens below the last one are covered: the views they declare disappear until they are on
    /// top again. Two items with the same key fail the path, which keeps its previous screens.
    /// </remarks>
    /// <param name="stack">The node of the stack.</param>
    /// <param name="entries">The scope that reads the path and returns the screens of its items.</param>
    /// <param name="root">The screen at the bottom of the stack.</param>
    /// <param name="environment">The environment of the screens.</param>
    /// <returns>The nodes of the screens, from the bottom to the top.</returns>
    public IReadOnlyList<Node> ReconcileScreens(Node stack, ScopeView entries, View root, ViewEnvironment environment) =>
        ReconcileScopeContent(entries, environment, stack.Id + ScreensScopeSuffix, (scope, previous) =>
            ReconcileScreens(stack, root, scope, environment, previous));

    /// <inheritdoc/>
    /// <remarks>
    /// Avalonia realizes a row during its layout: the row is built at once, so that it shows in this frame, and the next
    /// update runs its lifecycles. During an update, the row is built after the tree.
    /// </remarks>
    void IRowRealizer.Realize(RowHost container, object row)
    {
        RowRoot root = _rows.Add(container, (RowEntry)row);
        if (!_updating)
        {
            ReconcileRow(root);
            _host.RequestUpdate();
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The next update releases the scopes of the row and runs its <c>OnDisappear</c> actions.
    /// </remarks>
    void IRowRealizer.Recycle(RowHost container)
    {
        if (_rows.Remove(container))
        {
            container.Child = null;
            if (!_updating)
            {
                _host.RequestUpdate();
            }
        }
    }

    // A component, a list or a lifecycle appeared in the template of a control, or left it, outside an update: the next
    // one evaluates the scope of the control again, which then knows what its template contains. The rows of a list
    // have no scope and are applied at each update.
    private void RequestUpdateOf(Node control)
    {
        if (control.Scope is { LastView: not { BuildsOnce: true } } scope)
        {
            scope.MarkDirty();
        }
        else
        {
            _host.RequestUpdate();
        }
    }

    // Applies a realized row as a root, in the environment of the content of its list, and shows it in its container.
    private void ReconcileRow(RowRoot row)
    {
        Node list = row.Entry.List;
        _rowComponent = _rows.ComponentOf(list);
        try
        {
            row.Node = Reconcile(row.Node, row.Entry.View, list.Environment.ForContentOf(list.View), row.Entry.Slot);
        }
        finally
        {
            _rowComponent = null;
        }

        row.LastVisit = _pass;
        Control control = row.Node.Root;
        if (!ReferenceEquals(row.Host.Child, control))
        {
            ControlTree.Detach(control);
            row.Host.Child = control;
        }
    }

    // After the tree, the realized rows of the lists still in the tree, with the views of the last update of their lists;
    // the rows of a list in a row wait for that row. The rows of the lists that left the tree are released.
    private void ReconcileRows()
    {
        for (List<RowRoot> rows = _rows.Unvisited(_pass, IsKept); rows.Count > 0; rows = _rows.Unvisited(_pass, IsKept))
        {
            rows.ForEach(ReconcileRow);
        }

        foreach (RowRoot gone in _rows.Sweep(_pass, IsKept))
        {
            gone.Host.Child = null;
        }
    }

    // The place of the root view: that of the root, followed by the suffix of the content of each component that returns
    // the next one ("r.", "r.."). A component with modifiers keeps the place of its wrapper, and a group that of its stack.
    private static bool IsRootPlace(string id) => id.AsSpan().TrimEnd(ScopeContentSuffix) is RootId;

    // The zoom of the window belongs to the root view (spec/zoom.md): elsewhere, '.Zoom' is reported once and ignored.
    private void ReportMisplacedZoom(Node node)
    {
        if (node.MisplacedZoomReported)
        {
            return;
        }

        node.MisplacedZoomReported = true;
        Report(new InvalidOperationException(
            $"The modifier '.Zoom' was set on a '{node.View.GetType().Name}' that is not the root view, so it is ignored. " +
            "Set it on the view that the 'Body' of the root component returns."));
    }

    // A scope in a place that holds one control (the root, a decoration, a template): a content made of several views is
    // a group, which stacks them vertically.
    private Node ReconcileScope(ScopeView view, ViewEnvironment environment, string id) =>
        ReconcileScopeContent(view, environment, id, (scope, previous) =>
            [Reconcile(previous is { Count: > 0 } ? previous[0] : null, scope.Content!, environment, id + ScopeContentSuffix)])[0];

    // A scope among the children of a container is a fragment: when its content is a group, its views take their places
    // among the children of the container, below the place of the scope, with the modifiers of the scope (as for a
    // group). A scope whose content is one view keeps its modifiers around it. Updating a fragment alone needs nothing
    // more: while one of its scopes is dirty, its parents are visited, and the container arranges its children again.
    private IReadOnlyList<Node> ReconcileFragment(ScopeView view, ViewEnvironment environment, string slot) =>
        ReconcileScopeContent(view, environment, slot, (scope, previous) =>
            FragmentNodes(view, scope.Content!, environment, slot, previous));

    private List<Node> FragmentNodes(
        ScopeView view, View content, ViewEnvironment environment, string slot, IReadOnlyList<Node>? previousNodes)
    {
        var previous = new Dictionary<string, Node>();
        foreach (Node node in previousNodes ?? [])
        {
            previous.TryAdd(node.Slot, node);
        }

        ScopeView modifiers = view with { Key = null };
        bool modified = !modifiers.HasNoModifiers();
        var nodes = new List<Node>();
        if (content is GroupView group)
        {
            var slots = new ChildSlots(slot + ScopeContentSuffix);
            int position = 0;
            foreach (View child in Ui.Unfold(group))
            {
                View placed = modified ? child.Inherit(modifiers, position) : child;
                position++;
                string childSlot = slots.Of(placed);
                if (placed is ScopeView nested)
                {
                    nodes.AddRange(ReconcileFragment(nested, environment, childSlot));
                }
                else
                {
                    nodes.Add(ReconcileAt(previous, placed, environment, childSlot));
                }
            }
        }
        else
        {
            View single = modified
                ? new ZStackView([content]) { Alignment = Primitives.Alignment.TopLeft }.CopyFrom(modifiers)
                : content;
            previous.TryGetValue(slot, out Node? existing);
            Node node = Reconcile(existing, single, environment, slot + ScopeContentSuffix);
            node.Slot = slot;
            nodes.Add(node);
        }

        return nodes;
    }

    // The screens of a stack, each in a place that holds one control; those below the last one are covered.
    private List<Node> ReconcileScreens(
        Node stack, View root, Scope entries, ViewEnvironment environment, IReadOnlyList<Node>? previousScreens)
    {
        var previous = new Dictionary<string, Node>();
        foreach (Node screen in previousScreens ?? [])
        {
            previous.TryAdd(screen.Slot, screen);
        }

        var slots = new ChildSlots(stack.Id);
        var screens = new List<Node>();
        foreach (View screen in (IEnumerable<View>)[root, .. ScreensOf(entries.Content!)])
        {
            screens.Add(ReconcileAt(previous, screen, environment, slots.Of(screen)));
        }

        _covered.Cover(entries, screens.Take(screens.Count - 1).Select(screen => screen.Slot));
        return screens;
    }

    // One screen per item of the path; the error shown in place of the entries (in Debug) is one screen, on top.
    private static IEnumerable<View> ScreensOf(View entries) => entries is GroupView group ? Ui.Unfold(group) : [entries];

    // Applies a view at its place among the children of a container, reusing the node that held that place.
    private Node ReconcileAt(Dictionary<string, Node> previous, View view, ViewEnvironment environment, string slot)
    {
        previous.TryGetValue(slot, out Node? existing);
        Node node = Reconcile(existing, view, environment, slot);
        node.Slot = slot;
        return node;
    }

    // The steps shared by a scope in one place and by a fragment: find or create the scope at its place, re-evaluate its
    // Body when needed, keep its nodes when nothing changed, otherwise reconcile its content while collecting its
    // descendant scopes and owning the lifecycles declared in it.
    private IReadOnlyList<Node> ReconcileScopeContent(
        ScopeView view, ViewEnvironment environment, string id, Func<Scope, IReadOnlyList<Node>?, IReadOnlyList<Node>> reconcile)
    {
        if (!_scopes.TryGetValue(id, out Scope? scope) || !ReferenceEquals(scope.Identity, view.Identity))
        {
            if (scope is not null)
            {
                Release(scope);
            }

            scope = new Scope(_host.RequestUpdate, id, view.Identity);
            _scopes[id] = scope;
            if (view.Identity is Component component)
            {
                Display(component);
            }
        }

        _scopeVisits++;
        scope.LastVisit = _pass;
        _collectors.TryPeek(out List<Scope>? parent);
        parent?.Add(scope);

        // A scope built once (the screen of a navigation entry that creates a component) is built at its first visit only.
        bool reevaluate = view.BuildsOnce
            ? scope.Content is null
            : scope.IsDirty || scope.Content is null || InputsChanged(view, scope.LastView)
                || (scope.HasFailed && scope.Environment != environment);
        scope.LastView = view;
        _content.TryGetValue(scope, out IReadOnlyList<Node>? previous);

        if (!reevaluate
            && previous is not null
            && scope.Environment is { } cached
            && cached == environment
            && !scope.Descendants.Any(d => d.IsDirty))
        {
            foreach (Scope descendant in scope.Descendants)
            {
                descendant.LastVisit = _pass;
            }

            parent?.AddRange(scope.Descendants);
            _reused++;
            return previous;
        }

        View? last = scope.Content;
        if (reevaluate)
        {
            Evaluate(scope, view, environment);
        }

        // A content that cannot be displayed (two children with the same key, a template that throws) is replaced by its
        // error when errors are shown, by the previous content otherwise, which puts the controls already updated back as
        // they were, then by nothing. A theme can be the cause (its templates): the scope is evaluated again in another
        // environment.
        IReadOnlyList<Node>? nodes = TryReconcile(scope, previous, reconcile, out Exception? failure);
        scope.HasFailed = nodes is null || (scope.HasFailed && !reevaluate);
        if (nodes is null && ShowErrors && failure is not null)
        {
            scope.Content = ErrorViews.Describe(failure, environment.Theme);
            nodes = TryReconcile(scope, previous, reconcile, out _);
        }

        if (nodes is null && last is not null && !ReferenceEquals(last, scope.Content))
        {
            scope.Content = last;
            nodes = TryReconcile(scope, previous, reconcile, out _);
        }

        if (nodes is null)
        {
            scope.Content = s_nothing;
            scope.EvaluatedPass = _pass;
            nodes = TryReconcile(scope, previous: null, reconcile, out _) ?? [];
        }

        parent?.AddRange(scope.Descendants);
        scope.Environment = environment;
        _content[scope] = nodes;
        return nodes;
    }

    // Computes the content of a scope. A Body that throws shows its error when errors are shown; otherwise it keeps its
    // previous content, or shows nothing. It is computed again when some state it read before throwing changes. A scope
    // built once records no state: what its build reads concerns neither it nor the scopes around it.
    private void Evaluate(Scope scope, ScopeView view, ViewEnvironment environment)
    {
        try
        {
            scope.Content = view.BuildsOnce
                ? scope.Evaluate(() => Scope.Untracked(() => Build(view)))
                : scope.Evaluate(() => Build(view));
        }
        catch (Exception exception)
        {
            scope.Content = ShowErrors ? ErrorViews.Describe(exception, environment.Theme) : scope.Content ?? s_nothing;
            Report(exception);
        }

        scope.EvaluatedPass = _pass;
        _evaluated++;
    }

    // Reconciles the content of a scope while collecting its descendant scopes and owning the lifecycles declared in it;
    // returns null when an exception stops it, and the exception. What the attempt visited is then forgotten: the scopes are released and the
    // lifecycles end, unless the next attempt visits them (a scope without environment is never kept as it is).
    private IReadOnlyList<Node>? TryReconcile(
        Scope scope,
        IReadOnlyList<Node>? previous,
        Func<Scope, IReadOnlyList<Node>?, IReadOnlyList<Node>> reconcile,
        out Exception? failure)
    {
        failure = null;
        var inner = new List<Scope>();
        int depth = _depth;
        long visits = _lifecycles.Visits;
        long lists = _rows.Visits;
        _collectors.Push(inner);
        _owners.Push(scope);
        try
        {
            IReadOnlyList<Node> nodes = reconcile(scope, previous);
            scope.Descendants = inner;
            return nodes;
        }
        catch (Exception exception)
        {
            _depth = depth;
            foreach (Scope visited in inner)
            {
                visited.LastVisit = NeverVisited;
                visited.Environment = null;
            }

            _lifecycles.Discard(visits);
            _rows.Discard(lists);
            scope.Descendants = [];
            Report(exception);
            failure = exception;
            return null;
        }
        finally
        {
            _collectors.Pop();
            _owners.Pop();
        }
    }

    // A component keeps its content as long as its state does not change; a view method as long as its arguments are
    // equal; an anonymous block (ForEach, Observe) is re-evaluated when its parent was, because its parameters may have
    // changed.
    private static bool InputsChanged(ScopeView view, ScopeView? last) => view switch
    {
        { Identity: Component } => false,
        { Inputs: { } inputs } => !Equals(inputs, last?.Inputs),
        _ => !ReferenceEquals(view, last),
    };

    // A view method also follows Refresh() of the component that calls it: skipped when its arguments are equal, it
    // would otherwise miss a plain field that Refresh() announces.
    private View Build(ScopeView view)
    {
        if (view.Inputs is not null)
        {
            CurrentComponent()?.TrackRefresh();
        }

        return view.Build();
    }

    // The component whose view is being reconciled.
    private Component? CurrentComponent() =>
        _owners.Select(owner => owner.Identity).OfType<Component>().FirstOrDefault() ?? _rowComponent;

    private void Release(Scope scope)
    {
        scope.Release();
        _content.Remove(scope);
        _covered.Forget(scope);
        if (scope.Identity is Component component)
        {
            EndDisplay(component);
        }
    }

    // Gives a component access to the theme catalog (Component.Themes).
    private void Display(Component component)
    {
        _displays[component] = _displays.GetValueOrDefault(component) + 1;
        component.Host = _host;
    }

    // Takes it back once no scope shows the component any more, unless another window shows it.
    private void EndDisplay(Component component)
    {
        int displays = _displays[component] - 1;
        if (displays > 0)
        {
            _displays[component] = displays;
            return;
        }

        _displays.Remove(component);
        if (ReferenceEquals(component.Host, _host))
        {
            component.Host = null;
        }
    }

    // Kept by the update: visited, not re-evaluated, and still the scope at its place.
    private bool IsKept(Scope? owner) =>
        owner is not null
        && owner.LastVisit == _pass
        && owner.EvaluatedPass != _pass
        && _scopes.TryGetValue(owner.Id, out Scope? live)
        && ReferenceEquals(live, owner);
}
