// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.State;
using MartletUI.Theming;

namespace MartletUI.Views;

/// <summary>
/// Provides the chainable modifiers of views, in the style of SwiftUI.
/// </summary>
/// <remarks>
/// Each modifier returns a copy of the view, of the same type. The same modifiers exist for components in
/// <see cref="ComponentModifiers"/>.
/// </remarks>
public static class Modifiers
{
    /// <summary>
    /// Sets the stable identity of a view in a list, which keeps its control, focus and hover when the order changes.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="key">The identity of the view among its siblings.</param>
    /// <returns>A copy of the view with the key.</returns>
    public static T Key<T>(this T view, string key)
        where T : View => (T)(AsView(view) with { Key = key });

    /// <summary>
    /// Sets the same inner spacing on every side.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="all">The spacing of every side.</param>
    /// <returns>A copy of the view with the padding.</returns>
    public static T Padding<T>(this T view, float all)
        where T : View => (T)(AsView(view) with { Padding = new(all) });

    /// <summary>
    /// Sets a horizontal and a vertical inner spacing.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="horizontal">The spacing of the left and right sides.</param>
    /// <param name="vertical">The spacing of the top and bottom sides.</param>
    /// <returns>A copy of the view with the padding.</returns>
    public static T Padding<T>(this T view, float horizontal, float vertical)
        where T : View => (T)(AsView(view) with { Padding = new(horizontal, vertical) });

    /// <summary>
    /// Sets the inner spacing of each side.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="left">The spacing of the left side.</param>
    /// <param name="top">The spacing of the top side.</param>
    /// <param name="right">The spacing of the right side.</param>
    /// <param name="bottom">The spacing of the bottom side.</param>
    /// <returns>A copy of the view with the padding.</returns>
    public static T Padding<T>(this T view, float left, float top, float right, float bottom)
        where T : View => (T)(AsView(view) with { Padding = new(left, top, right, bottom) });

    /// <summary>
    /// Sets a fixed width.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="width">The width, in device-independent units.</param>
    /// <returns>A copy of the view with the width.</returns>
    public static T Width<T>(this T view, float width)
        where T : View => (T)(AsView(view) with { Width = width });

    /// <summary>
    /// Sets a fixed height.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="height">The height, in device-independent units.</param>
    /// <returns>A copy of the view with the height.</returns>
    public static T Height<T>(this T view, float height)
        where T : View => (T)(AsView(view) with { Height = height });

    /// <summary>
    /// Sets a fixed size.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="width">The width, in device-independent units.</param>
    /// <param name="height">The height, in device-independent units.</param>
    /// <returns>A copy of the view with the size.</returns>
    public static T Size<T>(this T view, float width, float height)
        where T : View => (T)(AsView(view) with { Width = width, Height = height });

    /// <summary>
    /// Makes the view fill the available width.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <returns>A copy of the view that fills the width.</returns>
    public static T FillWidth<T>(this T view)
        where T : View => (T)(AsView(view) with { Width = float.PositiveInfinity });

    /// <summary>
    /// Makes the view fill the available height.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <returns>A copy of the view that fills the height.</returns>
    public static T FillHeight<T>(this T view)
        where T : View => (T)(AsView(view) with { Height = float.PositiveInfinity });

    /// <summary>
    /// Makes the view take a share of the remaining space on the main axis of its stack.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="factor">The share of the remaining space, relative to the other growing views.</param>
    /// <returns>A copy of the view that grows.</returns>
    public static T Grow<T>(this T view, float factor = 1)
        where T : View => (T)(AsView(view) with { Grow = factor });

    /// <summary>
    /// Sets the alignment of the view on the cross axis of its stack.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="align">The alignment.</param>
    /// <returns>A copy of the view with the alignment.</returns>
    public static T AlignSelf<T>(this T view, Align align)
        where T : View => (T)(AsView(view) with { SelfAlign = align });

    /// <summary>
    /// Sets the background color.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="color">A fixed color, a role or a named color of the theme.</param>
    /// <returns>A copy of the view with the background.</returns>
    public static T Background<T>(this T view, ColorValue color)
        where T : View => (T)(AsView(view) with { Background = color });

    /// <summary>
    /// Sets a border; the border takes its own space, as in CSS.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="color">The border color.</param>
    /// <param name="width">The border thickness.</param>
    /// <returns>A copy of the view with the border.</returns>
    public static T Border<T>(this T view, ColorValue color, float width = 1)
        where T : View => (T)(AsView(view) with { BorderColor = color, BorderWidth = width });

    /// <summary>
    /// Sets the corner radius.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="radius">The corner radius.</param>
    /// <returns>A copy of the view with the corner radius.</returns>
    public static T Radius<T>(this T view, float radius)
        where T : View => (T)(AsView(view) with { CornerRadius = radius });

    /// <summary>
    /// Sets the text color of the view and its descendants.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="color">A fixed color, a role or a named color of the theme.</param>
    /// <returns>A copy of the view with the text color.</returns>
    public static T Foreground<T>(this T view, ColorValue color)
        where T : View => (T)(AsView(view) with { Foreground = color });

    /// <summary>
    /// Sets the font size of the view and its descendants.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="size">The font size, in device-independent units.</param>
    /// <returns>A copy of the view with the font size.</returns>
    public static T FontSize<T>(this T view, float size)
        where T : View => (T)(AsView(view) with { FontSize = size });

    /// <summary>
    /// Makes the text of the view and its descendants bold, with the bold weight of the theme.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="bold"><see langword="true"/> for bold text; <see langword="false"/> for regular text.</param>
    /// <returns>A copy of the view with the weight.</returns>
    public static T Bold<T>(this T view, bool bold = true)
        where T : View => (T)(AsView(view) with { Bold = bold });

    /// <summary>
    /// Sets which parts of the labels of the view and its descendants are shown, as <c>labelStyle</c> in SwiftUI:
    /// <c>Button("Delete", Icons.Trash, Delete).LabelStyle(LabelStyle.IconOnly)</c>.
    /// </summary>
    /// <remarks>
    /// It applies to <c>Label</c> views and to the buttons with an icon. A button that shows its icon alone is still
    /// named by its text for assistive technologies.
    /// </remarks>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="style">The parts to show.</param>
    /// <returns>A copy of the view with the label style.</returns>
    public static T LabelStyle<T>(this T view, LabelStyle style)
        where T : View => (T)(AsView(view) with { LabelStyle = style });

    /// <summary>
    /// Sets a built-in text style of the theme.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="style">The text style.</param>
    /// <returns>A copy of the view with the text style.</returns>
    public static T Font<T>(this T view, TextStyle style)
        where T : View => (T)(AsView(view) with { TextStyle = style, TextStyleName = null });

    /// <summary>
    /// Sets a text style of the theme by name, including the styles added with
    /// <see cref="Theming.Theme.WithTextStyle"/>.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="styleName">The name of the text style, case-insensitive.</param>
    /// <returns>A copy of the view with the text style.</returns>
    public static T Font<T>(this T view, string styleName)
        where T : View => (T)(AsView(view) with { TextStyle = null, TextStyleName = styleName });

    /// <summary>
    /// Dresses the view and its descendants with a family of the catalog, by name: <c>Button("OK").Theme("Sable")</c>.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="name">The name of a family (or a theme) of the catalog, light or dark depending on the mode;
    /// <see langword="null"/> for the theme of the parent.</param>
    /// <returns>A copy of the view with the theme.</returns>
    public static T Theme<T>(this T view, string? name)
        where T : View => (T)(AsView(view) with { Theme = null, ThemeFamily = null, ThemeName = name });

    /// <summary>
    /// Dresses the view and its descendants with a theme family, light or dark depending on the mode.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="family">The theme family.</param>
    /// <returns>A copy of the view with the theme.</returns>
    public static T Theme<T>(this T view, ThemeFamily family)
        where T : View => (T)(AsView(view) with { Theme = null, ThemeFamily = family, ThemeName = null });

    /// <summary>
    /// Dresses the view and its descendants with an exact theme, whose variant does not change with the mode.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="theme">The theme.</param>
    /// <returns>A copy of the view with the theme.</returns>
    public static T Theme<T>(this T view, Theme theme)
        where T : View => (T)(AsView(view) with { Theme = theme, ThemeFamily = null, ThemeName = null });

    /// <summary>
    /// Forces the light or dark variant of the current family on the view and its descendants.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="scheme">The color scheme; <see langword="null"/> to follow the parent, or the system.</param>
    /// <returns>A copy of the view with the color scheme.</returns>
    public static T ColorScheme<T>(this T view, ColorScheme? scheme)
        where T : View => (T)(AsView(view) with { Scheme = scheme });

    /// <summary>
    /// Binds the zoom of the window to a state: Ctrl + / Ctrl − / Ctrl 0 (Cmd on macOS) write it, and setting it zooms the
    /// window.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only the root view zooms the window: the view that the <c>Body</c> of the root component returns. On another view,
    /// the modifier is reported as an error and ignored.
    /// </para>
    /// <para>
    /// The zoom goes from 0.5 to 3 (1 is 100 %), on top of the scale factor of the display: the layout is computed again
    /// at the new size, and text stays sharp. A value outside these bounds zooms to the nearest one, which is written back
    /// to the state; a value that is not a number counts as 1. The shortcuts step by 0.1, and Ctrl 0 writes 1; a menu item
    /// with the same shortcut takes it over.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// [State] private partial double Zoom { get; set; } = 1;
    ///
    /// public override View Body =&gt; VStack(Toolbar(), Content()).Zoom(Bind.Zoom);   // Zoom += 0.1 zooms in
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The root view.</param>
    /// <param name="zoom">The binding of the zoom; 1 is 100 %.</param>
    /// <returns>A copy of the view with the zoom.</returns>
    public static T Zoom<T>(this T view, Binding<double> zoom)
        where T : View => (T)(AsView(view) with { ZoomSetting = ZoomSetting.Bound(zoom) });

    /// <summary>
    /// Sets a fixed zoom of the window: the zoom shortcuts do nothing, and <c>.Zoom(1)</c> turns zooming off.
    /// </summary>
    /// <remarks>
    /// Only the root view zooms the window: the view that the <c>Body</c> of the root component returns. The zoom goes
    /// from 0.5 to 3 (1 is 100 %), on top of the scale factor of the display; a value outside these bounds zooms to the
    /// nearest one.
    /// </remarks>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The root view.</param>
    /// <param name="zoom">The zoom; 1 is 100 %.</param>
    /// <returns>A copy of the view with the zoom.</returns>
    public static T Zoom<T>(this T view, double zoom)
        where T : View => (T)(AsView(view) with { ZoomSetting = ZoomSetting.Fixed(zoom) });

    /// <summary>
    /// Declares how a navigation stack draws the screen of its entries of type <typeparamref name="T"/>: a view computed
    /// again with its entry.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An entry is drawn by the destination of its type, else of its nearest base class, else of an interface that it
    /// implements: <c>.Destination&lt;Route&gt;(…)</c> draws every <c>Route</c>. A stack has one destination per type; a
    /// later one replaces it. An entry that no destination draws shows an error in place of its screen, as a view that
    /// throws does.
    /// </para>
    /// <para>
    /// The screen is drawn as a <c>ForEach</c> row: computed again when the state it reads changes, its state belongs to
    /// the entry (<c>todo.Bind.Title</c>). A screen with state of its own is a component, which C# sends to the other
    /// overload.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// NavigationStack(Home())
    ///     .Destination&lt;Todo&gt;(todo =&gt; TextField(todo.Bind.Title))
    ///     .Destination&lt;Project&gt;(project =&gt; new ProjectScreen(project))
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the entries that the destination draws.</typeparam>
    /// <param name="stack">The navigation stack.</param>
    /// <param name="destination">The function that draws the screen of an entry.</param>
    /// <param name="key">The function that identifies an entry (see <see cref="Ui.ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>);
    /// a screen keeps its place, its controls and its state as long as its entry is in the path.</param>
    /// <returns>A copy of the stack with the destination.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="destination"/> is <see langword="null"/>.</exception>
    public static NavigationStackView Destination<T>(
        this NavigationStackView stack, Func<T, View> destination, Func<T, object>? key = null)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(destination);
        return stack with { Destinations = NavigationDestination.Of(destination, key).AddTo(stack.Destinations) };
    }

    /// <summary>
    /// Declares how a navigation stack creates the screen of its entries of type <typeparamref name="T"/>: a component,
    /// created once per entry.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The component is created when its entry is pushed, without recording the state that the function reads, and keeps
    /// its state until the entry leaves the path: a covered screen keeps its state, a screen that leaves the path is
    /// released, and a value pushed again gets a new screen. C# picks this overload for a function that returns a
    /// component type.
    /// </para>
    /// <para>
    /// The rest is as in <see cref="Destination{T}(NavigationStackView, Func{T, View}, Func{T, object})"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// NavigationStack(ScrollView(Cards()))
    ///     .Destination&lt;Todo&gt;(todo =&gt; new TaskScreen(todo, store))
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the entries that the destination creates screens for.</typeparam>
    /// <param name="stack">The navigation stack.</param>
    /// <param name="screen">The function that creates the screen of an entry.</param>
    /// <param name="key">The function that identifies an entry (see <see cref="Ui.ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>);
    /// a screen keeps its place, its controls and its state as long as its entry is in the path.</param>
    /// <returns>A copy of the stack with the destination.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="screen"/> is <see langword="null"/>.</exception>
    public static NavigationStackView Destination<T>(
        this NavigationStackView stack, Func<T, Component> screen, Func<T, object>? key = null)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(screen);
        return stack with { Destinations = NavigationDestination.Of(screen, key).AddTo(stack.Destinations) };
    }

    /// <summary>
    /// Makes the view push a value on the nearest navigation stack when it is clicked, as a <c>NavigationLink</c> does.
    /// </summary>
    /// <remarks>
    /// The stack is the nearest one above the view, found when the view is clicked. The view gets the hover and pressed
    /// overlays of the theme, as with <c>.OnTap</c>, which this modifier replaces.
    /// </remarks>
    /// <example>
    /// <code>
    /// HStack(Text(todo.Title).Grow(), Text("›")).NavigationLink(todo)
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="value">The value pushed, such as the item that the screen shows.</param>
    /// <returns>A copy of the view that pushes the value when it is clicked.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    public static T NavigationLink<T>(this T view, object value)
        where T : View
    {
        ArgumentNullException.ThrowIfNull(value);
        return view.OnTap(() => Navigation.Push(value));
    }

    /// <summary>
    /// Makes the view clickable, with the hover and pressed overlays of the theme.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="action">The action run when the view is clicked.</param>
    /// <returns>A copy of the view that responds to clicks.</returns>
    public static T OnTap<T>(this T view, Action action)
        where T : View => (T)(AsView(view) with { TapAction = action });

    /// <summary>
    /// Makes the view clickable with an asynchronous action, whose errors are reported by the host.
    /// </summary>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="action">The asynchronous action run when the view is clicked.</param>
    /// <returns>A copy of the view that responds to clicks.</returns>
    public static T OnTap<T>(this T view, Func<Task> action)
        where T : View => (T)(AsView(view) with { TapAction = Ui.Async(action) });

    /// <summary>
    /// Makes the view clickable with an asynchronous action, which receives a token cancelled when the window closes.
    /// </summary>
    /// <remarks>
    /// The token belongs to the window, not to the view: the action runs on when the view disappears. An
    /// <see cref="OperationCanceledException"/> after the window closed is expected; another exception is reported.
    /// </remarks>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="action">The asynchronous action run when the view is clicked, which receives the token.</param>
    /// <returns>A copy of the view that responds to clicks.</returns>
    public static T OnTap<T>(this T view, Func<CancellationToken, Task> action)
        where T : View => (T)(AsView(view) with { TapAction = Ui.Async(action) });

    /// <summary>
    /// Runs an action once when the view appears: <c>TextField(Bind.Draft).OnAppear(LoadDraft)</c>.
    /// </summary>
    /// <remarks>
    /// The view appears when it enters the tree: an update of its <c>Body</c> does not run the action again. The action
    /// runs after the update, parents before their children; a state it changes schedules the next update.
    /// </remarks>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="action">The action run when the view appears.</param>
    /// <returns>A copy of the view with the action.</returns>
    public static T OnAppear<T>(this T view, Action action)
        where T : View => (T)(AsView(view) with { AppearAction = action });

    /// <summary>
    /// Runs an action once when the view disappears: <c>TextField(Bind.Draft).OnDisappear(SaveDraft)</c>.
    /// </summary>
    /// <remarks>
    /// The view disappears when it leaves the tree (a branch that closes, a row removed from a list) or when the window
    /// closes; moving its control, into a decoration for example, does not count. The action runs after the update,
    /// children before their parents, and at once when the window closes.
    /// </remarks>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="action">The action run when the view disappears.</param>
    /// <returns>A copy of the view with the action.</returns>
    public static T OnDisappear<T>(this T view, Action action)
        where T : View => (T)(AsView(view) with { DisappearAction = action });

    /// <summary>
    /// Runs a task while the view is displayed; the task is cancelled when the view disappears.
    /// </summary>
    /// <remarks>
    /// The task starts once per appearance, after the update, on the user interface thread: after an <c>await</c>, it
    /// resumes there, so its state changes are not concurrent. An update of the <c>Body</c> does not restart it; a task
    /// that reads state when it starts takes that state as its key: <c>.Task(key, …)</c>. An
    /// <see cref="OperationCanceledException"/> after cancellation is expected; another exception is reported.
    /// </remarks>
    /// <example>
    /// <code>
    /// Text($"Tick: {Tick}").Task(async cancellation =&gt;
    /// {
    ///     using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
    ///     while (await timer.WaitForNextTickAsync(cancellation))
    ///         Tick++;
    /// })
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="action">The task, which receives the token cancelled when the view disappears.</param>
    /// <returns>A copy of the view with the task.</returns>
    public static T Task<T>(this T view, Func<CancellationToken, Task> action)
        where T : View => (T)(AsView(view) with { TaskAction = action, TaskKey = null });

    /// <summary>
    /// Runs a task while the view is displayed, and starts it again when its key changes; the previous run is cancelled
    /// then, and when the view disappears.
    /// </summary>
    /// <remarks>
    /// The key is compared with <see cref="object.Equals(object, object)"/>; several values form a tuple:
    /// <c>.Task((Query, Page), …)</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Results().Task(Query, async cancellation =&gt; Matches = await SearchAsync(Query, cancellation))
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the view.</typeparam>
    /// <param name="view">The view to modify.</param>
    /// <param name="key">The value whose change starts the task again.</param>
    /// <param name="action">The task, which receives the token cancelled when it must stop.</param>
    /// <returns>A copy of the view with the task.</returns>
    public static T Task<T>(this T view, object? key, Func<CancellationToken, Task> action)
        where T : View => (T)(AsView(view) with { TaskAction = action, TaskKey = key });

    /// <summary>
    /// Places a view over this one (a badge, an overlay), aligned within its bounds.
    /// </summary>
    /// <param name="view">The view below.</param>
    /// <param name="overlay">The view on top.</param>
    /// <param name="alignment">The position of the overlay; centered by default.</param>
    /// <returns>The layered view.</returns>
    public static ZStackView Overlay(this View view, View overlay, Alignment? alignment = null) =>
        Ui.ZStack(view, overlay) with { Alignment = alignment ?? Primitives.Alignment.Center };

    /// <summary>
    /// Sets the space between the children of a stack.
    /// </summary>
    /// <param name="stack">The stack to modify.</param>
    /// <param name="spacing">The space between the children.</param>
    /// <returns>A copy of the stack with the spacing.</returns>
    public static StackView Spacing(this StackView stack, float spacing) => stack with { Spacing = spacing };

    /// <summary>
    /// Sets the alignment of the children of a stack on its cross axis.
    /// </summary>
    /// <param name="stack">The stack to modify.</param>
    /// <param name="align">The alignment of the children.</param>
    /// <returns>A copy of the stack with the alignment.</returns>
    public static StackView Alignment(this StackView stack, Align align) => stack with { CrossAlign = align };

    /// <summary>
    /// Shows a title in the center of a toolbar; a title too long for the space between the views ends with an ellipsis.
    /// </summary>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="title">The title, in the style that the theme gives to titles
    /// (<see cref="Theming.ToolbarTheme.TitleStyle"/>).</param>
    /// <returns>A copy of the toolbar with the title.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="title"/> is <see langword="null"/>.</exception>
    public static ToolbarView Title(this ToolbarView toolbar, string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return toolbar with { Title = Ui.Text(title) };
    }

    /// <summary>
    /// Shows a view in the center of a toolbar, such as a title with a look of its own or a search field.
    /// </summary>
    /// <remarks>
    /// The view takes the place of the first <c>Spacer()</c> of the bar, or follows its views when it has none. It is
    /// centered in the bar, or as near as the views on its sides allow.
    /// </remarks>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="title">The view.</param>
    /// <returns>A copy of the toolbar with the view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="title"/> is <see langword="null"/>.</exception>
    public static ToolbarView Title(this ToolbarView toolbar, View title)
    {
        ArgumentNullException.ThrowIfNull(title);
        return toolbar with { Title = title };
    }

    /// <summary>
    /// Sets the space between the views of a toolbar.
    /// </summary>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="spacing">The space between the views.</param>
    /// <returns>A copy of the toolbar with the spacing.</returns>
    public static ToolbarView Spacing(this ToolbarView toolbar, float spacing) => toolbar with { Spacing = spacing };

    /// <summary>
    /// Sets the vertical alignment of the views of a toolbar.
    /// </summary>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="align">The alignment of the views.</param>
    /// <returns>A copy of the toolbar with the alignment.</returns>
    public static ToolbarView Alignment(this ToolbarView toolbar, Align align) => toolbar with { CrossAlign = align };

    /// <summary>
    /// Sets custom colors on a toolbar.
    /// </summary>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="variant">The colors of the toolbar.</param>
    /// <returns>A copy of the toolbar with the colors.</returns>
    public static ToolbarView Style(this ToolbarView toolbar, ToolbarVariant variant) =>
        toolbar with { Variant = variant, StyleName = null };

    /// <summary>
    /// Sets a toolbar style of the theme by name, added with <see cref="Theming.Theme.WithToolbarStyle"/>.
    /// </summary>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="styleName">The name of the style, case-insensitive.</param>
    /// <returns>A copy of the toolbar with the style.</returns>
    public static ToolbarView Style(this ToolbarView toolbar, string styleName) =>
        toolbar with { Variant = null, StyleName = styleName };

    /// <summary>
    /// Replaces the look of this toolbar only; for every toolbar, use the template of the theme.
    /// </summary>
    /// <param name="toolbar">The toolbar to modify.</param>
    /// <param name="template">The function that builds the look of the toolbar from its views and its title.</param>
    /// <returns>A copy of the toolbar with the template.</returns>
    public static ToolbarView Template(this ToolbarView toolbar, Func<ToolbarState, View> template) =>
        toolbar with { CustomTemplate = template };

    /// <summary>
    /// Sets the space between the children of a scroll view.
    /// </summary>
    /// <param name="scrollView">The scroll view to modify.</param>
    /// <param name="spacing">The space between the children.</param>
    /// <returns>A copy of the scroll view with the spacing.</returns>
    public static ScrollViewView Spacing(this ScrollViewView scrollView, float spacing) => scrollView with { Spacing = spacing };

    /// <summary>
    /// Sets the alignment of the children of a scroll view on its cross axis.
    /// </summary>
    /// <param name="scrollView">The scroll view to modify.</param>
    /// <param name="align">The alignment of the children.</param>
    /// <returns>A copy of the scroll view with the alignment.</returns>
    public static ScrollViewView Alignment(this ScrollViewView scrollView, Align align) => scrollView with { CrossAlign = align };

    /// <summary>
    /// Sets the space between the rows of a list.
    /// </summary>
    /// <param name="list">The list to modify.</param>
    /// <param name="spacing">The space between the rows.</param>
    /// <returns>A copy of the list with the spacing.</returns>
    public static ListView Spacing(this ListView list, float spacing) => list with { Spacing = spacing };

    /// <summary>
    /// Sets the alignment of the rows of a list on its cross axis.
    /// </summary>
    /// <param name="list">The list to modify.</param>
    /// <param name="align">The alignment of the rows.</param>
    /// <returns>A copy of the list with the alignment.</returns>
    public static ListView Alignment(this ListView list, Align align) => list with { CrossAlign = align };

    /// <summary>
    /// Binds the scroll position of a list to the key of the row at an anchor: scrolling writes the key, and setting it
    /// scrolls to its row, as <c>scrollPosition(id:anchor:)</c> in SwiftUI.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The key of a row is the key given to <c>ForEach</c>, the identifier of an <see cref="IIdentifiable{TId}"/> item,
    /// or the <c>.Key(…)</c> of another row. Rows whose key is of another type, or that have none, are not counted.
    /// </para>
    /// <para>
    /// Scrolling writes the key once per row that reaches the anchor, not once per pixel. Setting the key scrolls the row
    /// to the anchor, as far as the content allows, building it first if it is out of view; a key that no row has is
    /// ignored. The binding is read on its own: a view that does not read the state is not computed again when the list
    /// scrolls. In a scroll view, the list scrolls the scroll view.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// List(Todos, TodoRow).ScrollPosition(Bind.LastAdded, Align.End)   // LastAdded = todo.Id shows the new task
    /// </code>
    /// </example>
    /// <typeparam name="TKey">The type of the keys of the rows; nullable, to hold <see langword="null"/> when no row
    /// with such a key is in view.</typeparam>
    /// <param name="list">The list to modify.</param>
    /// <param name="position">The binding of the key of the row at the anchor.</param>
    /// <param name="anchor">The point of the viewport whose row the position names: <see cref="Align.Start"/>, the first
    /// row in view, even partly; <see cref="Align.Center"/>, the row at the center; or <see cref="Align.End"/>, the last
    /// row in view.</param>
    /// <returns>A copy of the list with the scroll position.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="anchor"/> is neither <see cref="Align.Start"/>,
    /// <see cref="Align.Center"/> nor <see cref="Align.End"/>.</exception>
    public static ListView ScrollPosition<TKey>(this ListView list, Binding<TKey?> position, Align anchor = Align.Start) =>
        list with { Position = ScrollPositionBinding.Of(position, anchor) };

    /// <summary>
    /// Binds the scroll position of a scroll view to the key of the child at an anchor: scrolling writes the key, and
    /// setting it scrolls to its child, as <c>scrollPosition(id:anchor:)</c> in SwiftUI.
    /// </summary>
    /// <remarks>
    /// The children that the position names are those with a key: the <c>.Key(…)</c> of a child (a <see cref="string"/>),
    /// the key given to <c>ForEach</c> or the identifier of an <see cref="IIdentifiable{TId}"/> item. The binding works as
    /// that of a list (see <see cref="ScrollPosition{TKey}(ListView, Binding{TKey}, Align)"/>).
    /// </remarks>
    /// <example>
    /// <code>
    /// ScrollView(Intro(), Details().Key("details"), Footer()).ScrollPosition(Bind.Section)   // Section = "details"
    /// </code>
    /// </example>
    /// <typeparam name="TKey">The type of the keys of the children; nullable, to hold <see langword="null"/> when no
    /// child with such a key is in view.</typeparam>
    /// <param name="scrollView">The scroll view to modify.</param>
    /// <param name="position">The binding of the key of the child at the anchor.</param>
    /// <param name="anchor">The point of the viewport whose child the position names: <see cref="Align.Start"/>,
    /// <see cref="Align.Center"/> or <see cref="Align.End"/>.</param>
    /// <returns>A copy of the scroll view with the scroll position.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="anchor"/> is neither <see cref="Align.Start"/>,
    /// <see cref="Align.Center"/> nor <see cref="Align.End"/>.</exception>
    public static ScrollViewView ScrollPosition<TKey>(
        this ScrollViewView scrollView, Binding<TKey?> position, Align anchor = Align.Start) =>
        scrollView with { Position = ScrollPositionBinding.Of(position, anchor) };

    /// <summary>
    /// Sets the position of the layers that are smaller than the stack.
    /// </summary>
    /// <param name="stack">The layered view to modify.</param>
    /// <param name="alignment">The position of the layers.</param>
    /// <returns>A copy of the layered view with the alignment.</returns>
    public static ZStackView Alignment(this ZStackView stack, Alignment alignment) => stack with { Alignment = alignment };

    /// <summary>
    /// Sets the horizontal alignment of a text in its place.
    /// </summary>
    /// <param name="text">The text to modify.</param>
    /// <param name="align">The alignment of the text.</param>
    /// <returns>A copy of the text with the alignment.</returns>
    public static TextView TextAlignment(this TextView text, TextAlign align) => text with { TextAlign = align };

    /// <summary>
    /// Sets a built-in style on a button.
    /// </summary>
    /// <param name="button">The button to modify.</param>
    /// <param name="style">The style.</param>
    /// <returns>A copy of the button with the style.</returns>
    public static ButtonView Style(this ButtonView button, ButtonStyle style) =>
        button with { Style = style, Variant = null, StyleName = null };

    /// <summary>
    /// Sets custom colors on a button.
    /// </summary>
    /// <param name="button">The button to modify.</param>
    /// <param name="variant">The colors of the button.</param>
    /// <returns>A copy of the button with the colors.</returns>
    public static ButtonView Style(this ButtonView button, ButtonVariant variant) =>
        button with { Variant = variant, StyleName = null };

    /// <summary>
    /// Sets a button style of the theme by name, including the styles added with
    /// <see cref="Theming.Theme.WithButtonStyle"/>.
    /// </summary>
    /// <param name="button">The button to modify.</param>
    /// <param name="styleName">The name of the style, case-insensitive.</param>
    /// <returns>A copy of the button with the style.</returns>
    public static ButtonView Style(this ButtonView button, string styleName) =>
        button with { Variant = null, StyleName = styleName };

    /// <summary>
    /// Replaces the look of this button only; for every button, use the template of the theme.
    /// </summary>
    /// <param name="button">The button to modify.</param>
    /// <param name="template">The function that builds the look of the button from its state.</param>
    /// <returns>A copy of the button with the template.</returns>
    public static ButtonView Template(this ButtonView button, Func<ButtonState, View> template) =>
        button with { CustomTemplate = template };

    /// <summary>
    /// Replaces the look of this checkbox only; for every checkbox, use the template of the theme.
    /// </summary>
    /// <param name="checkbox">The checkbox to modify.</param>
    /// <param name="template">The function that builds the look of the checkbox from its state.</param>
    /// <returns>A copy of the checkbox with the template.</returns>
    public static CheckboxView Template(this CheckboxView checkbox, Func<CheckboxState, View> template) =>
        checkbox with { CustomTemplate = template };

    /// <summary>
    /// Replaces the look of this text field only; for every text field, use the template of the theme.
    /// </summary>
    /// <param name="field">The text field to modify.</param>
    /// <param name="template">The function that builds the look of the field from its state.</param>
    /// <returns>A copy of the text field with the template.</returns>
    public static TextFieldView Template(this TextFieldView field, Func<TextFieldState, View> template) =>
        field with { CustomTemplate = template };

    /// <summary>
    /// Sets the keyboard shortcut of a menu item, active even when the menus are closed: <c>.Shortcut("Ctrl+N")</c>
    /// (Cmd+N on macOS).
    /// </summary>
    /// <param name="item">The menu item to modify.</param>
    /// <param name="gesture">The shortcut, as read by <see cref="KeyGesture.Parse"/>.</param>
    /// <returns>A copy of the menu item with the shortcut.</returns>
    /// <exception cref="ArgumentException"><paramref name="gesture"/> is not a valid shortcut.</exception>
    public static MenuItemView Shortcut(this MenuItemView item, string gesture) => item with { Gesture = KeyGesture.Parse(gesture) };

    /// <summary>
    /// Sets the keyboard shortcut of a menu item, active even when the menus are closed.
    /// </summary>
    /// <param name="item">The menu item to modify.</param>
    /// <param name="gesture">The shortcut.</param>
    /// <returns>A copy of the menu item with the shortcut.</returns>
    public static MenuItemView Shortcut(this MenuItemView item, KeyGesture gesture) => item with { Gesture = gesture };

    /// <summary>
    /// Enables or disables a menu item; a disabled item is dimmed, and neither its click nor its shortcut runs the action.
    /// </summary>
    /// <param name="item">The menu item to modify.</param>
    /// <param name="enabled"><see langword="true"/> to enable the item; <see langword="false"/> to disable it.</param>
    /// <returns>A copy of the menu item.</returns>
    public static MenuItemView Enabled(this MenuItemView item, bool enabled = true) => item with { IsEnabled = enabled };

    /// <summary>
    /// Shows or hides a check mark before the label of a menu item, for example on the chosen item of exclusive choices.
    /// </summary>
    /// <param name="item">The menu item to modify.</param>
    /// <param name="isChecked"><see langword="true"/> to show the check mark.</param>
    /// <returns>A copy of the menu item.</returns>
    public static MenuItemView Checked(this MenuItemView item, bool isChecked = true) => item with { IsChecked = isChecked };

    /// <summary>
    /// Gives a menu item a role that the system places itself: <c>.Role(MenuRole.About)</c> puts the item in the
    /// application menu of macOS, as "About Martlet Todo"; on Windows and Linux, the item stays in its menu.
    /// </summary>
    /// <param name="item">The menu item to modify.</param>
    /// <param name="role">The role of the item.</param>
    /// <returns>A copy of the menu item with the role.</returns>
    public static MenuItemView Role(this MenuItemView item, MenuRole role) => item with { Role = role };

    // A "with" expression needs a record type: a type parameter is not one, so views are copied as View.
    private static View AsView(View view) => view;
}
