// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;
using MartletUI.Rendering;
using MartletUI.Runtime;
using MartletUI.State;

namespace MartletUI.Views;

/// <summary>
/// Provides the factories of views: the domain-specific language of the framework.
/// </summary>
/// <remarks>
/// Import it with <c>using static MartletUI.Views.Ui;</c>, and views need no <see langword="new"/>. Factories
/// set no style: everything comes from the theme and can be overridden by modifiers. Children always come first;
/// spacing, alignment and other settings are modifiers.
/// </remarks>
public static class Ui
{
    /// <summary>
    /// Creates a single line of text.
    /// </summary>
    /// <param name="content">The text to display.</param>
    /// <returns>The text view.</returns>
    public static TextView Text(string content) => new(content);

    /// <summary>
    /// Creates a push button.
    /// </summary>
    /// <param name="label">The text of the button.</param>
    /// <param name="action">The action run when the button is clicked.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(string label, Action? action = null) => new(label, action);

    /// <summary>
    /// Creates a push button that runs an asynchronous action: <c>Button("Load", LoadAsync)</c>.
    /// </summary>
    /// <remarks>
    /// The interface updates before and after each <see langword="await"/>. An exception is reported by the host,
    /// prefixed with <c>[Martlet]</c>, instead of closing the application. An action that must stop when the window
    /// closes takes a token: <c>Button("Load", async cancellation =&gt; …)</c>.
    /// </remarks>
    /// <param name="label">The text of the button.</param>
    /// <param name="action">The asynchronous action run when the button is clicked.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(string label, Func<Task> action) => new(label, Async(action));

    /// <summary>
    /// Creates a push button that runs an asynchronous action, which receives a token cancelled when the window closes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The token belongs to the window, not to the button: the action runs on when the button disappears, and work tied
    /// to a view belongs in <c>.Task(…)</c>. A method whose only parameter is a token, optional or not, picks this
    /// overload: <c>Button("Load", store.LoadAsync)</c>.
    /// </para>
    /// <para>
    /// An <see cref="OperationCanceledException"/> after the window closed is expected; another exception is reported by
    /// the host, as for any action.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// Button("Load", async cancellation =&gt; Items = await api.GetItemsAsync(cancellation))
    /// </code>
    /// </example>
    /// <param name="label">The text of the button.</param>
    /// <param name="action">The asynchronous action run when the button is clicked, which receives the token.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(string label, Func<CancellationToken, Task> action) => new(label, Async(action));

    /// <summary>
    /// Creates a push button with an icon before its text, as <c>Button("Delete", systemImage: "trash")</c> in SwiftUI.
    /// </summary>
    /// <remarks>
    /// The icon has the color of the text and follows its size. For an icon alone, or any other view:
    /// <c>Button(Icon(Icons.Trash), Delete)</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Button("Delete", Icons.Trash, Delete).Style(ButtonStyle.Danger)
    /// </code>
    /// </example>
    /// <param name="label">The text of the button.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="action">The action run when the button is clicked.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(string label, Svg icon, Action? action = null) =>
        Button(Label(label, icon), action);

    /// <summary>
    /// Creates a push button with an icon before its text, that runs an asynchronous action.
    /// </summary>
    /// <param name="label">The text of the button.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="action">The asynchronous action run when the button is clicked.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(string label, Svg icon, Func<Task> action) =>
        Button(Label(label, icon), action);

    /// <summary>
    /// Creates a push button with an icon before its text, that runs an asynchronous action with a cancellation token.
    /// </summary>
    /// <param name="label">The text of the button.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="action">The asynchronous action run when the button is clicked, which receives a token cancelled
    /// when the window closes.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(string label, Svg icon, Func<CancellationToken, Task> action) =>
        Button(Label(label, icon), action);

    /// <summary>
    /// Creates a push button that shows a view instead of a text: an icon alone, a title above a subtitle…
    /// </summary>
    /// <remarks>
    /// The texts and the icons of the view take the font and the color of the style of the button. A view that
    /// stretches, such as a row with a <c>Spacer()</c>, stretches the button.
    /// </remarks>
    /// <example>
    /// <code>
    /// Button(Icon(Icons.Trash), Delete)
    /// Button(HStack(Text("Account"), Spacer(), Icon(Icons.Chevron)), OpenAccount).Style(ButtonStyle.Ghost)
    /// </code>
    /// </example>
    /// <param name="label">The view shown in the button.</param>
    /// <param name="action">The action run when the button is clicked.</param>
    /// <returns>The button view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public static ButtonView Button(View label, Action? action = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        return new ButtonView(TitleOf(label), action) { Content = label };
    }

    /// <summary>
    /// Creates a push button that shows a view and runs an asynchronous action.
    /// </summary>
    /// <param name="label">The view shown in the button.</param>
    /// <param name="action">The asynchronous action run when the button is clicked.</param>
    /// <returns>The button view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public static ButtonView Button(View label, Func<Task> action) => Button(label, Async(action));

    /// <summary>
    /// Creates a push button that shows a view and runs an asynchronous action with a cancellation token.
    /// </summary>
    /// <param name="label">The view shown in the button.</param>
    /// <param name="action">The asynchronous action run when the button is clicked, which receives a token cancelled
    /// when the window closes.</param>
    /// <returns>The button view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> is <see langword="null"/>.</exception>
    public static ButtonView Button(View label, Func<CancellationToken, Task> action) => Button(label, Async(action));

    /// <summary>
    /// Creates a push button whose views are those of a block, side by side, as <c>Button(action) { … }</c> in SwiftUI
    /// (see <see cref="VStack(Action)"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// Button(Delete, () =&gt;
    /// {
    ///     Icon(Icons.Trash);
    ///     Text("Delete");
    /// });
    /// </code>
    /// </example>
    /// <param name="action">The action run when the button is clicked.</param>
    /// <param name="label">The block, whose views are shown in the button, from left to right.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(Action action, [ViewBuilder] Action label) => Button(HStack(label), action);

    /// <summary>
    /// Creates a push button whose views are those of a block, that runs an asynchronous action.
    /// </summary>
    /// <param name="action">The asynchronous action run when the button is clicked.</param>
    /// <param name="label">The block, whose views are shown in the button, from left to right.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(Func<Task> action, [ViewBuilder] Action label) => Button(HStack(label), action);

    /// <summary>
    /// Creates a push button whose views are those of a block, that runs an asynchronous action with a cancellation
    /// token.
    /// </summary>
    /// <param name="action">The asynchronous action run when the button is clicked, which receives a token cancelled
    /// when the window closes.</param>
    /// <param name="label">The block, whose views are shown in the button, from left to right.</param>
    /// <returns>The button view.</returns>
    public static ButtonView Button(Func<CancellationToken, Task> action, [ViewBuilder] Action label) =>
        Button(HStack(label), action);

    /// <summary>
    /// Creates an icon, in the color of the text around it and in proportion to its size, as a symbol in SwiftUI.
    /// </summary>
    /// <remarks>
    /// <c>.Foreground(…)</c>, <c>.FontSize(…)</c> and <c>.Font(…)</c> change it as a text; <c>.Size(…)</c> gives it an
    /// exact size.
    /// </remarks>
    /// <param name="icon">The SVG of the icon.</param>
    /// <returns>The icon view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="icon"/> is <see langword="null"/>.</exception>
    public static IconView Icon(Svg icon)
    {
        ArgumentNullException.ThrowIfNull(icon);
        return new IconView(icon);
    }

    /// <summary>
    /// Creates an icon followed by a title, as <c>Label</c> in SwiftUI; the theme gives the space between them
    /// (<see cref="Theming.IconTheme"/>).
    /// </summary>
    /// <param name="title">The title.</param>
    /// <param name="icon">The icon.</param>
    /// <returns>The label view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="title"/> or <paramref name="icon"/> is
    /// <see langword="null"/>.</exception>
    public static LabelView Label(string title, Svg icon)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(icon);
        return new LabelView(title, icon);
    }

    /// <summary>
    /// Creates a text field bound to state: <c>TextField(Bind.Draft, "Name")</c> reads and writes <c>Draft</c>.
    /// </summary>
    /// <param name="text">The binding to the text.</param>
    /// <param name="placeholder">The text shown while the field is empty.</param>
    /// <param name="onSubmit">The action run when the user presses Enter.</param>
    /// <returns>The text field view.</returns>
    public static TextFieldView TextField(Binding<string> text, string placeholder = "", Action? onSubmit = null) =>
        TextField(text.Value, text.Set, placeholder, onSubmit) with { BindingTarget = text.Target };

    /// <summary>
    /// Creates a text field with a computed value: the value, then what to do when the user changes it.
    /// </summary>
    /// <param name="value">The text shown by the field.</param>
    /// <param name="onChange">The action that receives the text typed by the user.</param>
    /// <param name="placeholder">The text shown while the field is empty.</param>
    /// <param name="onSubmit">The action run when the user presses Enter.</param>
    /// <returns>The text field view.</returns>
    public static TextFieldView TextField(string value, Action<string>? onChange, string placeholder = "", Action? onSubmit = null) =>
        new(value, onChange) { Placeholder = placeholder, OnSubmit = onSubmit };

    /// <summary>
    /// Creates a checkbox bound to state: <c>Checkbox(todo.Bind.Done)</c>.
    /// </summary>
    /// <param name="isChecked">The binding to the checked state.</param>
    /// <param name="label">The label of the checkbox.</param>
    /// <returns>The checkbox view.</returns>
    public static CheckboxView Checkbox(Binding<bool> isChecked, string? label = null) =>
        Checkbox(isChecked.Value, isChecked.Set, label) with { BindingTarget = isChecked.Target };

    /// <summary>
    /// Creates a checkbox with a computed value: the value, then what to do when the user toggles it.
    /// </summary>
    /// <param name="isChecked">A value indicating whether the box is checked.</param>
    /// <param name="onChange">The action that receives the new value.</param>
    /// <param name="label">The label of the checkbox.</param>
    /// <returns>The checkbox view.</returns>
    public static CheckboxView Checkbox(bool isChecked, Action<bool>? onChange = null, string? label = null) =>
        new(isChecked, onChange, label);

    /// <summary>
    /// Creates a vertical stack.
    /// </summary>
    /// <remarks>
    /// The children are spaced by the theme (<see cref="Theming.Theme.Spacing"/>) unless <c>.Spacing(…)</c> is set. The
    /// stack stretches on its own when a child stretches (<c>Spacer()</c>, <c>.Grow()</c>, <c>.FillWidth()</c>).
    /// <see langword="null"/> children are ignored and groups are unfolded in place.
    /// </remarks>
    /// <param name="children">The views of the stack, from top to bottom.</param>
    /// <returns>The stack view.</returns>
    public static StackView VStack(params View?[] children) => Stack(Axis.Vertical, children);

    /// <summary>
    /// Creates a vertical stack whose children are the views of a block, as in SwiftUI.
    /// </summary>
    /// <remarks>
    /// In the block, a statement that creates a view adds it to the stack, and <see langword="if"/>,
    /// <see langword="else"/>, <see langword="switch"/> and local variables decide which views are added. For a fixed list
    /// of views, pass them as arguments instead: <c>VStack(a, b)</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// VStack(() =&gt;
    /// {
    ///     Header();
    ///     if (IsLoggedIn)
    ///         Text($"Hello, {Name}!");
    ///     else
    ///         Button("Sign in", SignIn);
    /// })
    /// </code>
    /// </example>
    /// <param name="content">The block, whose views are the children of the stack, from top to bottom.</param>
    /// <returns>The stack view.</returns>
    public static StackView VStack([ViewBuilder] Action content) => Stack(Axis.Vertical, ViewCollector.Collect(content, content));

    /// <summary>
    /// Creates a horizontal stack, with the same rules as <see cref="VStack(View[])"/>; children are centered vertically.
    /// </summary>
    /// <param name="children">The views of the stack, from left to right.</param>
    /// <returns>The stack view.</returns>
    public static StackView HStack(params View?[] children) => Stack(Axis.Horizontal, children);

    /// <summary>
    /// Creates a horizontal stack whose children are the views of a block (see <see cref="VStack(Action)"/>).
    /// </summary>
    /// <param name="content">The block, whose views are the children of the stack, from left to right.</param>
    /// <returns>The stack view.</returns>
    public static StackView HStack([ViewBuilder] Action content) => Stack(Axis.Horizontal, ViewCollector.Collect(content, content));

    /// <summary>
    /// Creates views stacked from top to bottom that scroll vertically when they do not fit, as in SwiftUI.
    /// </summary>
    /// <remarks>
    /// The children follow the rules of <see cref="VStack(View[])"/>, at their natural height: a <c>Spacer()</c> takes no
    /// space. The scroll view fills the space it is given. Every child is built: for a long or unbounded collection, use a
    /// list, which builds only the rows in view.
    /// </remarks>
    /// <example>
    /// <code>
    /// VStack(Toolbar(), ScrollView(Header(), Form(), Footer()))   // the toolbar stays, the rest scrolls below it
    /// </code>
    /// </example>
    /// <param name="children">The views that scroll, from top to bottom.</param>
    /// <returns>The scroll view.</returns>
    public static ScrollViewView ScrollView(params View?[] children) => ScrollView(Axis.Vertical, children);

    /// <summary>
    /// Creates views stacked along an axis that scroll along it when they do not fit, as
    /// <c>ScrollView(.horizontal)</c> does in SwiftUI.
    /// </summary>
    /// <remarks>
    /// Along <see cref="Axis.Horizontal"/>, the children follow the rules of <see cref="HStack(View[])"/>, and the scroll
    /// view fills the width it is given and takes the height of its content. Along <see cref="Axis.Vertical"/>, it is
    /// <see cref="ScrollView(View[])"/>.
    /// </remarks>
    /// <example>
    /// <code>
    /// ScrollView(Axis.Horizontal, ForEach(Photos, PhotoTile))
    /// </code>
    /// </example>
    /// <param name="axis">The direction in which the children are stacked and scrolled.</param>
    /// <param name="children">The views that scroll, from the start of the axis to its end.</param>
    /// <returns>The scroll view.</returns>
    public static ScrollViewView ScrollView(Axis axis, params View?[] children) =>
        new(axis, Flatten(children)) { CrossAlign = CrossAlignOf(axis) };

    /// <summary>
    /// Creates views that scroll vertically, from the views of a block (see <see cref="VStack(Action)"/> and
    /// <see cref="ScrollView(View[])"/>).
    /// </summary>
    /// <param name="content">The block, whose views scroll, from top to bottom.</param>
    /// <returns>The scroll view.</returns>
    public static ScrollViewView ScrollView([ViewBuilder] Action content) =>
        ScrollView(Axis.Vertical, ViewCollector.Collect(content, content));

    /// <summary>
    /// Creates views that scroll along an axis, from the views of a block (see <see cref="VStack(Action)"/> and
    /// <see cref="ScrollView(Axis, View[])"/>).
    /// </summary>
    /// <param name="axis">The direction in which the views are stacked and scrolled.</param>
    /// <param name="content">The block, whose views scroll, from the start of the axis to its end.</param>
    /// <returns>The scroll view.</returns>
    public static ScrollViewView ScrollView(Axis axis, [ViewBuilder] Action content) =>
        ScrollView(axis, ViewCollector.Collect(content, content));

    /// <summary>
    /// Creates rows that scroll vertically and are built only while they are in view, as <c>List</c> does in SwiftUI
    /// and <c>LazyColumn</c> in Jetpack Compose.
    /// </summary>
    /// <remarks>
    /// Each child is a row, and a <c>ForEach</c> gives one row per item: a list of 10,000 items builds the few rows that
    /// the window shows, and the next ones as they scroll into view. The rows follow the rules of the children of
    /// <see cref="VStack(View[])"/>, at their natural height; the list fills the space it is given. A row that scrolls
    /// out of view is released: its <c>OnDisappear</c> runs and its task is cancelled, unless it has the focus.
    /// </remarks>
    /// <example>
    /// <code>
    /// List(Text("Today"), ForEach(Today, TodoRow), Text("Later"), ForEach(Later, TodoRow))
    /// </code>
    /// </example>
    /// <param name="children">The rows, from top to bottom.</param>
    /// <returns>The list view.</returns>
    public static ListView List(params View?[] children) => List(Axis.Vertical, children);

    /// <summary>
    /// Creates rows that scroll along an axis and are built only while they are in view (see <see cref="List(View[])"/>).
    /// </summary>
    /// <remarks>
    /// Along <see cref="Axis.Horizontal"/>, the rows follow the rules of the children of <see cref="HStack(View[])"/>, and
    /// the list fills the width it is given and takes the height of its rows.
    /// </remarks>
    /// <param name="axis">The direction in which the rows are stacked and scrolled.</param>
    /// <param name="children">The rows, from the start of the axis to its end.</param>
    /// <returns>The list view.</returns>
    public static ListView List(Axis axis, params View?[] children) =>
        new(axis, Flatten(children)) { CrossAlign = CrossAlignOf(axis) };

    /// <summary>
    /// Creates rows that scroll vertically and are built only while they are in view, from the views of a block (see
    /// <see cref="VStack(Action)"/> and <see cref="List(View[])"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// List(() =&gt;
    /// {
    ///     Text("Today");
    ///     ForEach(Today, TodoRow);
    ///     if (ShowLater)
    ///         ForEach(Later, TodoRow);
    /// })
    /// </code>
    /// </example>
    /// <param name="content">The block, whose views are the rows, from top to bottom.</param>
    /// <returns>The list view.</returns>
    public static ListView List([ViewBuilder] Action content) => List(Axis.Vertical, ViewCollector.Collect(content, content));

    /// <summary>
    /// Creates rows that scroll along an axis and are built only while they are in view, from the views of a block (see
    /// <see cref="VStack(Action)"/> and <see cref="List(Axis, View[])"/>).
    /// </summary>
    /// <param name="axis">The direction in which the rows are stacked and scrolled.</param>
    /// <param name="content">The block, whose views are the rows, from the start of the axis to its end.</param>
    /// <returns>The list view.</returns>
    public static ListView List(Axis axis, [ViewBuilder] Action content) => List(axis, ViewCollector.Collect(content, content));

    /// <summary>
    /// Creates one row per item, which scroll vertically and are built only while they are in view:
    /// <c>List(items, row, key)</c> is <c>List(ForEach(items, row, key))</c>.
    /// </summary>
    /// <example>
    /// <code>
    /// List(Todos, TodoRow)   // 10,000 items: the rows in view are built
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="row">The function that builds the row of an item.</param>
    /// <param name="key">The function that identifies an item (see <see cref="ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>).</param>
    /// <returns>The list view.</returns>
    public static ListView List<T>(IEnumerable<T> items, Func<T, View> row, Func<T, object>? key = null) =>
        List(Axis.Vertical, items, row, key);

    /// <summary>
    /// Creates one row per item, which scroll along an axis and are built only while they are in view:
    /// <c>List(axis, items, row, key)</c> is <c>List(axis, ForEach(items, row, key))</c>.
    /// </summary>
    /// <example>
    /// <code>
    /// List(Axis.Horizontal, Photos, PhotoTile)   // tiles from left to right
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="axis">The direction in which the rows are stacked and scrolled.</param>
    /// <param name="items">The items.</param>
    /// <param name="row">The function that builds the row of an item.</param>
    /// <param name="key">The function that identifies an item (see <see cref="ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>).</param>
    /// <returns>The list view.</returns>
    public static ListView List<T>(Axis axis, IEnumerable<T> items, Func<T, View> row, Func<T, object>? key = null) =>
        List(axis, ForEach(items, row, key));

    /// <summary>
    /// Creates a stack of screens that keeps its path: the root, then one screen per value pushed, drawn by the destination
    /// of its type; the last one is shown.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A <c>NavigationLink</c> pushes a value, <c>Navigation.Back()</c> goes back, from any action below the stack: no
    /// path is passed by hand. The path is created with the stack and released with it: it survives the updates of the
    /// view that declares the stack and a hot reload, and starts again from the root when a condition removes the stack
    /// and shows it again. The application does not read it; one that needs to (a deep link, a test, saving where the
    /// user is) gives its own: see <see cref="NavigationStack{T}(StateList{T}, View)"/>.
    /// </para>
    /// <para>
    /// The screens below the top one are kept, hidden, and come back as they were left: scroll position, caret, focus.
    /// They disappear when they are covered (<c>OnDisappear</c>, their tasks cancelled) and appear again when they are on
    /// top.
    /// </para>
    /// <para>
    /// The stack draws its screens and nothing else: a screen shows its own title and back button, with any views, or
    /// with a <see cref="Toolbar(View[])"/>. Alt+← (and Cmd+[ on macOS) and the back button of the mouse
    /// go back in the innermost visible stack that can go back; a key that the focused field uses, such as Option+← on
    /// macOS, stays with the field.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// NavigationStack(List(store.Todos, todo =&gt; NavigationLink(todo.Title, todo)))
    ///     .Destination&lt;Todo&gt;(todo =&gt; new TaskScreen(todo, store))
    /// </code>
    /// </example>
    /// <param name="root">The screen at the bottom of the stack, shown when nothing is pushed.</param>
    /// <returns>The navigation stack view.</returns>
    public static NavigationStackView NavigationStack(View root) => new(root);

    /// <summary>
    /// Creates a stack of screens whose path belongs to the application: the root, then one screen per item of the path,
    /// drawn by the destination of its type; the last one is shown.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The application reads where the user is, tests it and saves it. Adding an item pushes its screen
    /// (<c>Path.Add(todo)</c>), removing the last one goes back, and <c>Path.Clear()</c> goes back to the root; a
    /// <c>NavigationLink</c> and <c>Navigation</c> write the same path. The path is read by the stack, not by the view
    /// that declares it, which pushing a screen does not compute again.
    /// </para>
    /// <para>
    /// The rest is as in <see cref="NavigationStack(View)"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// public StateList&lt;Todo&gt; Path { get; } = [];
    ///
    /// public override View Body =&gt;
    ///     NavigationStack(Path, List(store.Todos, todo =&gt; NavigationLink(todo.Title, todo)))
    ///         .Destination&lt;Todo&gt;(todo =&gt; new TaskScreen(todo, store));
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the items of the path.</typeparam>
    /// <param name="path">The items whose screens are pushed on the root, from the bottom to the top.</param>
    /// <param name="root">The screen at the bottom of the stack, shown when the path is empty.</param>
    /// <returns>The navigation stack view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    public static NavigationStackView NavigationStack<T>(StateList<T> path, View root)
    {
        ArgumentNullException.ThrowIfNull(path);
        return new NavigationStackView(root) { Path = new NavigationPath<T>(path) };
    }

    /// <summary>
    /// Creates a stack of screens whose path belongs to the application, with the destination of its items:
    /// <c>NavigationStack(path, root).Destination(destination, key)</c> in one call.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The screen of an item is drawn as a <c>ForEach</c> row: a scope computed again when the state it reads changes,
    /// whose state belongs to the item (<c>todo.Bind.Title</c>). A screen with state of its own is a component: see
    /// <see cref="NavigationStack{T}(StateList{T}, View, Func{T, Component}, Func{T, object})"/>.
    /// </para>
    /// <para>
    /// The rest is as in <see cref="NavigationStack{T}(StateList{T}, View)"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// NavigationStack(Path,
    ///     List(Todos, todo =&gt; Button(todo.Title, () =&gt; Path.Add(todo))),
    ///     todo =&gt; TextField(todo.Bind.Title))
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the items of the path.</typeparam>
    /// <param name="path">The items whose screens are pushed on the root, from the bottom to the top.</param>
    /// <param name="root">The screen at the bottom of the stack, shown when the path is empty.</param>
    /// <param name="destination">The function that draws the screen of an item.</param>
    /// <param name="key">The function that identifies an item (see <see cref="ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>);
    /// a screen keeps its place, its controls and its state as long as its item is in the path.</param>
    /// <returns>The navigation stack view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="destination"/> is
    /// <see langword="null"/>.</exception>
    public static NavigationStackView NavigationStack<T>(
        StateList<T> path, View root, Func<T, View> destination, Func<T, object>? key = null) =>
        NavigationStack(path, root).Destination(destination, key);

    /// <summary>
    /// Creates a stack of screens whose path belongs to the application, with a destination that creates a component per
    /// item: <c>NavigationStack(path, root).Destination(screen, key)</c> in one call.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The component is created when its item is pushed, without recording the state that the function reads, and keeps
    /// its state until the item leaves the path: a covered screen keeps its state, a screen that leaves the path is
    /// released, and an item pushed again gets a new screen. C# picks this overload for a function that returns a
    /// component type.
    /// </para>
    /// <para>
    /// The rest is as in <see cref="NavigationStack{T}(StateList{T}, View)"/>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // A form with a draft of its own: kept while a sub-screen covers it, gone when it is popped.
    /// NavigationStack(Path, Home(), todo =&gt; new TodoEditor(todo))
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the items of the path.</typeparam>
    /// <param name="path">The items whose screens are pushed on the root, from the bottom to the top.</param>
    /// <param name="root">The screen at the bottom of the stack, shown when the path is empty.</param>
    /// <param name="screen">The function that creates the screen of an item.</param>
    /// <param name="key">The function that identifies an item (see <see cref="ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>);
    /// a screen keeps its place, its controls and its state as long as its item is in the path.</param>
    /// <returns>The navigation stack view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="screen"/> is
    /// <see langword="null"/>.</exception>
    public static NavigationStackView NavigationStack<T>(
        StateList<T> path, View root, Func<T, Component> screen, Func<T, object>? key = null) =>
        NavigationStack(path, root).Destination(screen, key);

    /// <summary>
    /// Creates a button that shows a view, such as an icon and a title, and pushes a value (see
    /// <see cref="NavigationLink(string, object)"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// NavigationLink(Label("Settings", Icons.Gear), new Route.Settings())
    /// </code>
    /// </example>
    /// <param name="label">The view shown in the button.</param>
    /// <param name="value">The value pushed, such as the item that the screen shows.</param>
    /// <returns>The button view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="label"/> or <paramref name="value"/> is
    /// <see langword="null"/>.</exception>
    public static ButtonView NavigationLink(View label, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Button(label, () => Navigation.Push(value));
    }

    /// <summary>
    /// Creates a button that pushes a value on the nearest navigation stack: the destination of its type draws its screen.
    /// </summary>
    /// <remarks>
    /// The stack is the nearest one above the button, found when the button is clicked: a link in a row of a list, in a
    /// component or in a screen pushes on the stack that shows it. Any view pushes a value with
    /// <c>.NavigationLink(value)</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// List(store.Todos, todo =&gt; NavigationLink(todo.Title, todo))
    /// </code>
    /// </example>
    /// <param name="label">The text of the button.</param>
    /// <param name="value">The value pushed, such as the item that the screen shows.</param>
    /// <returns>The button view.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    public static ButtonView NavigationLink(string label, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Button(label, () => Navigation.Push(value));
    }

    /// <summary>
    /// Creates a bar of views side by side, such as the header of a screen: buttons, a title, a search field.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The bar is a row, as <see cref="HStack(View[])"/>, that fills the width: a <c>Spacer()</c> sends the next views to
    /// the right. <c>.Title("Tasks")</c> shows a title in the center; a title elsewhere is a <c>Text</c> among the views.
    /// </para>
    /// <para>
    /// Its look is that of the theme (<see cref="Theming.ToolbarTheme"/>), in the style that <c>.Style("selection")</c>
    /// names; modifiers replace it for this bar only: <c>.Background(…)</c>, <c>.Border(…)</c>, <c>.Radius(…)</c>,
    /// <c>.Height(…)</c>, <c>.Padding(…)</c>, <c>.Spacing(…)</c>.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// VStack(
    ///     Toolbar(
    ///             Button("‹ Tasks", Navigation.Back).Style(ButtonStyle.Ghost),
    ///             Spacer(),
    ///             Button("Delete", Delete).Style(ButtonStyle.Danger))
    ///         .Title(todo.Title),
    ///     TextField(todo.Bind.Title))
    /// </code>
    /// </example>
    /// <param name="children">The views of the bar, from left to right.</param>
    /// <returns>The toolbar view.</returns>
    public static ToolbarView Toolbar(params View?[] children) => new(Flatten(children));

    /// <summary>
    /// Creates a bar whose views are those of a block (see <see cref="VStack(Action)"/>).
    /// </summary>
    /// <param name="content">The block, whose views are those of the bar, from left to right.</param>
    /// <returns>The toolbar view.</returns>
    public static ToolbarView Toolbar([ViewBuilder] Action content) =>
        new(Flatten(ViewCollector.Collect(content, content)));

    /// <summary>
    /// Creates layers, the last child on top, centered unless <c>.Alignment(…)</c> is set.
    /// </summary>
    /// <param name="children">The layers, from bottom to top.</param>
    /// <returns>The layered view.</returns>
    public static ZStackView ZStack(params View?[] children) => new(Flatten(children));

    /// <summary>
    /// Creates layers whose views are those of a block, the last one on top (see <see cref="VStack(Action)"/>).
    /// </summary>
    /// <param name="content">The block, whose views are the layers, from bottom to top.</param>
    /// <returns>The layered view.</returns>
    public static ZStackView ZStack([ViewBuilder] Action content) => new(Flatten(ViewCollector.Collect(content, content)));

    /// <summary>
    /// Creates several views presented as one; in a stack, they take their places among the children of the stack.
    /// </summary>
    /// <remarks>
    /// As in SwiftUI, a modifier of the group applies to each child that does not set it itself:
    /// <c>HStack(Group(a, b).Padding(8))</c> pads <c>a</c> and <c>b</c>, side by side. The key of a group identifies it:
    /// it is placed above the keys of its children.
    /// </remarks>
    /// <param name="children">The views of the group.</param>
    /// <returns>The group view.</returns>
    public static GroupView Group(params View?[] children) => new(Flatten(children));

    /// <summary>
    /// Creates several views presented as one, from a block: the reusable piece of a view, as
    /// <c>@ViewBuilder var details: some View</c> in SwiftUI (see <see cref="VStack(Action)"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// private View Details() =&gt; Group(() =&gt;
    /// {
    ///     Text("Size: 42");
    ///     if (HasColor)
    ///         Text("Color: blue");
    /// });
    /// </code>
    /// </example>
    /// <param name="content">The block, whose views are those of the group.</param>
    /// <returns>The group view.</returns>
    public static GroupView Group([ViewBuilder] Action content) => new(Flatten(ViewCollector.Collect(content, content)));

    /// <summary>
    /// Adds a view to the view builder block being run: a component, a variable, a conditional or a
    /// <see langword="switch"/> expression, which C# does not accept as statements.
    /// </summary>
    /// <remarks>
    /// A call that creates a view (<c>Text("a");</c>) is already a statement of the block: <c>Show</c> is for the other
    /// expressions. A <see langword="null"/> view adds nothing, as a <see langword="null"/> child does.
    /// </remarks>
    /// <example>
    /// <code>
    /// VStack(() =&gt;
    /// {
    ///     Show(_counter);
    ///     Show(Tab switch
    ///     {
    ///         Tab.Home =&gt; Home(),
    ///         Tab.Settings =&gt; Settings(),
    ///     });
    /// })
    /// </code>
    /// </example>
    /// <param name="view">The view to add, or <see langword="null"/> to add nothing.</param>
    /// <exception cref="InvalidOperationException">The call is not in a view builder block.</exception>
    public static void Show(View? view) => ViewCollector.Show(view);

    /// <summary>
    /// Creates a free drawing: <c>Canvas(d =&gt; d.FillCircle(d.Bounds.Center, 8, ColorRole.Accent)).Size(16, 16)</c>.
    /// </summary>
    /// <param name="draw">The function that draws the canvas; it is called again when the state it reads changes.</param>
    /// <returns>The canvas view.</returns>
    public static CanvasView Canvas(Action<DrawScope> draw) => new(draw);

    /// <summary>
    /// Creates flexible space that pushes the next views of its stack to the end.
    /// </summary>
    /// <returns>The spacer view.</returns>
    public static SpacerView Spacer() => new() { Grow = 1 };

    /// <summary>
    /// Creates an empty surface, shaped by its modifiers: <c>Box().Size(40, 40).Background(ColorRole.Accent)</c>.
    /// </summary>
    /// <returns>The box view.</returns>
    public static BoxView Box() => new();

    /// <summary>
    /// Creates a horizontal line with the thickness and color of the theme (<see cref="Theming.DividerTheme"/>); in a
    /// menu, a separator.
    /// </summary>
    /// <returns>The divider view.</returns>
    public static DividerView Divider() => new() { Width = float.PositiveInfinity };

    /// <summary>
    /// Creates one view per item, each re-evaluated on its own when the state it reads changes.
    /// </summary>
    /// <remarks>
    /// Checking a task, for example, re-evaluates its row only. The result mixes with the other children of a stack:
    /// <c>VStack(Header(), ForEach(todos, Row, t =&gt; t.Id), Footer())</c>.
    /// </remarks>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="row">The function that builds the view of an item.</param>
    /// <param name="key">The function that identifies an item, to keep focus and hover when the list changes; by
    /// default, the <see cref="IIdentifiable{TId}.Id"/> of an item that implements <see cref="IIdentifiable{TId}"/>,
    /// otherwise the item itself, its value or its instance, which two items may share.</param>
    /// <returns>The group of item views.</returns>
    public static GroupView ForEach<T>(IEnumerable<T> items, Func<T, View> row, Func<T, object>? key = null) =>
        new([.. items.Select(item => Row(item, key, () => row(item)))]);

    /// <summary>
    /// Creates the views of each item from a block, each row re-evaluated on its own, as <c>ForEach</c> in SwiftUI.
    /// </summary>
    /// <remarks>
    /// The block of a row runs in the scope of the row: checking a task re-evaluates its row only. Its views take their
    /// places among the children of the container (see <see cref="VStack(Action)"/>).
    /// </remarks>
    /// <example>
    /// <code>
    /// ForEach(Todos, todo =&gt;
    /// {
    ///     Row(todo);
    ///     if (todo.IsLate)
    ///         Text("Late").Foreground(ColorRole.Danger);
    /// })
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items.</param>
    /// <param name="row">The block of a row, which receives its item.</param>
    /// <param name="key">The function that identifies an item (see <see cref="ForEach{T}(IEnumerable{T}, Func{T, View}, Func{T, object})"/>).</param>
    /// <returns>The group of item views.</returns>
    public static GroupView ForEach<T>(IEnumerable<T> items, [ViewBuilder] Action<T> row, Func<T, object>? key = null) =>
        new([.. items.Select(item =>
            Row(item, key, () => new GroupView(Flatten(ViewCollector.Collect(row, () => row(item))))))]);

    /// <summary>
    /// Creates a block re-evaluated on its own when the state it reads changes, without creating a component.
    /// </summary>
    /// <param name="body">The function that builds the block.</param>
    /// <returns>The scope view.</returns>
    public static ScopeView Observe(Func<View> body) => new(body);

    /// <summary>
    /// Creates a block re-evaluated on its own when the state it reads changes, whose views are those of a view builder
    /// block (see <see cref="VStack(Action)"/>).
    /// </summary>
    /// <remarks>
    /// Among the children of a container, the views of the block take their places among the other children.
    /// </remarks>
    /// <example>
    /// <code>
    /// Observe(() =&gt;
    /// {
    ///     Text($"{Done}/{Total}");
    ///     if (Done == Total)
    ///         Text("All done");
    /// })
    /// </code>
    /// </example>
    /// <param name="content">The block, whose views are those of the scope.</param>
    /// <returns>The scope view.</returns>
    public static ScopeView Observe([ViewBuilder] Action content) =>
        new(() => new GroupView(Flatten(ViewCollector.Collect(content, content))));

    /// <summary>
    /// Creates the menu bar of the window: <c>MenuBar(Menu("&amp;File", MenuItem("New", New).Shortcut("Ctrl+N")))</c>.
    /// </summary>
    /// <remarks>
    /// The bar is placed in the <c>Body</c> like a view and follows the state. It is drawn at the top of the window, or
    /// handed to the system menu bar when the platform has one (macOS).
    /// </remarks>
    /// <param name="menus">The menus of the bar.</param>
    /// <returns>The menu bar view.</returns>
    public static MenuBarView MenuBar(params View?[] menus) => new([.. MenuEntries(menus).OfType<MenuView>()]);

    /// <summary>
    /// Creates a menu or a submenu.
    /// </summary>
    /// <param name="title">The title; the letter after <c>&amp;</c> is the access key.</param>
    /// <param name="items">The items, submenus, separators (<c>Divider()</c>) and lists (<c>ForEach</c>).</param>
    /// <returns>The menu view.</returns>
    public static MenuView Menu(string title, params View?[] items) => new(title, MenuEntries(items));

    /// <summary>
    /// Creates a menu item.
    /// </summary>
    /// <param name="label">The label; the letter after <c>&amp;</c> is the access key.</param>
    /// <param name="action">The action of the item.</param>
    /// <returns>The menu item view.</returns>
    public static MenuItemView MenuItem(string label, Action? action = null) => new(label, action);

    /// <summary>
    /// Creates a menu item that runs an asynchronous action; its errors are reported by the host, as for a button.
    /// </summary>
    /// <param name="label">The label; the letter after <c>&amp;</c> is the access key.</param>
    /// <param name="action">The asynchronous action of the item.</param>
    /// <returns>The menu item view.</returns>
    public static MenuItemView MenuItem(string label, Func<Task> action) => new(label, Async(action));

    /// <summary>
    /// Creates a menu item that runs an asynchronous action, which receives a token cancelled when the window closes,
    /// as for a button.
    /// </summary>
    /// <param name="label">The label; the letter after <c>&amp;</c> is the access key.</param>
    /// <param name="action">The asynchronous action of the item, which receives the token.</param>
    /// <returns>The menu item view.</returns>
    public static MenuItemView MenuItem(string label, Func<CancellationToken, Task> action) => new(label, Async(action));

    /// <summary>
    /// Creates a checked menu item bound to state: <c>MenuItem("Dark mode", Bind.DarkMode)</c> toggles it on each click.
    /// </summary>
    /// <param name="label">The label; the letter after <c>&amp;</c> is the access key.</param>
    /// <param name="isChecked">The binding to the checked state.</param>
    /// <returns>The menu item view.</returns>
    public static MenuItemView MenuItem(string label, Binding<bool> isChecked) =>
        new(label, () => isChecked.Set(!isChecked.Value)) { IsChecked = isChecked.Value };

    /// <summary>
    /// Wraps a task started by an action of the user interface, so that its errors are reported to the host that started
    /// it, without closing the application.
    /// </summary>
    /// <remarks>
    /// The task needs no token: it is not cancelled when the window closes, but it does not keep the window in memory
    /// either.
    /// </remarks>
    /// <param name="action">The asynchronous action.</param>
    /// <returns>The synchronous action that starts it.</returns>
    internal static Action Async(Func<Task> action) => Async(_ => action());

    /// <summary>
    /// Wraps a task started by an action of the user interface: it receives the token cancelled when the window closes,
    /// and its errors are reported to the host that started it, without closing the application.
    /// </summary>
    /// <remarks>
    /// The context of the action is taken before the first <see langword="await"/>, and the host is not held: a closed
    /// window is released while the task runs on. An <see cref="OperationCanceledException"/> after the window closed is
    /// expected and not reported. Outside an action, the token is <see cref="CancellationToken.None"/>, there is no host
    /// to report to, and an error propagates normally.
    /// </remarks>
    /// <param name="action">The asynchronous action, which receives the token.</param>
    /// <returns>The synchronous action that starts it.</returns>
    internal static Action Async(Func<CancellationToken, Task> action) => async () =>
    {
        ActionContext? context = RunningAction.Current;
        CancellationToken cancellation = context?.Cancellation ?? CancellationToken.None;
        try
        {
            await action(cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Expected: the window closed.
        }
        catch (Exception exception) when (context is { } running)
        {
            running.Report(exception);
        }
    };

    /// <summary>
    /// Returns the children of a group, ready to take their places among the children of a container.
    /// </summary>
    /// <remarks>
    /// Nested groups are unfolded too. As in SwiftUI, each modifier of a group applies to each of its children that does
    /// not set it itself; the key of the group is placed above the keys of its children.
    /// </remarks>
    /// <param name="group">The group.</param>
    /// <returns>The children of the group, with its modifiers.</returns>
    internal static IEnumerable<View> Unfold(GroupView group)
    {
        IEnumerable<View> children = group.Children.SelectMany(Expand);
        return group.HasNoModifiers() ? children : children.Select((child, position) => child.Inherit(group, position));
    }

    // The entries of a menu: as for a stack, null entries are ignored and groups are unfolded. ForEach rows are built
    // immediately, those of a ForEach in a row too: a menu has no scope of its own and follows the state of the view
    // that declares it.
    private static View[] MenuEntries(IEnumerable<View?> items) =>
        [.. Flatten(items).SelectMany(v => v is ScopeView scope ? MenuEntries([scope.Build()]) : [v])];

    /// <summary>
    /// Creates a row of <c>ForEach</c>, or the screen of an entry of a navigation stack: a scope identified by its item.
    /// </summary>
    /// <remarks>
    /// The key given to <c>ForEach</c> and the identifier of an item are keys: two rows that share one fail the list, as
    /// two siblings with the same key do. Without them, the item identifies its row, but equal items may repeat: the
    /// identity of a row falls back to its rank when another row of the container already has it.
    /// </remarks>
    /// <typeparam name="T">The type of the item.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="key">The function that identifies the item, or <see langword="null"/>.</param>
    /// <param name="build">The function that builds the row.</param>
    /// <returns>The scope of the row.</returns>
    internal static ScopeView Row<T>(T item, Func<T, object>? key, Func<View> build)
    {
        if (key is not null)
        {
            object? itemKey = key(item);
            return new ScopeView(build) { Key = itemKey?.ToString(), ItemKey = itemKey };
        }

        if (item is IIdentifiable identifiable)
        {
            return new ScopeView(build) { Key = identifiable.Key.ToString(), ItemKey = identifiable.Key };
        }

        return new ScopeView(build) { ItemIdentity = IdentityOf(item) };
    }

    private static string? IdentityOf<T>(T item)
    {
        if (item is null)
        {
            return null;
        }

        // A binding (ForEach(Tags.Bind, …)) is a new value on every update: its row is identified by what it binds, an
        // item of a list by its index. A computed binding binds nothing: its row keeps its place by its rank.
        if (item is IBinding binding)
        {
            return binding.Target is { } target ? $"{ReferenceKeys.Of(target.Owner)}.{target.Property}" : null;
        }

        if (typeof(T).IsValueType || item is string)
        {
            return item.ToString();
        }

        return ReferenceKeys.Of(item);
    }

    private static StackView Stack(Axis axis, View?[] children) => new(axis, Flatten(children)) { CrossAlign = CrossAlignOf(axis) };

    // The text of a button that shows a view, for its template and for assistive technologies.
    private static string TitleOf(View label) => label switch
    {
        LabelView { Title: var title } => title,
        TextView { Content: var text } => text,
        _ => "",
    };

    // As in SwiftUI, the children of a column start at its left edge, and those of a row are centered vertically.
    private static Align CrossAlignOf(Axis axis) => axis == Axis.Horizontal ? Align.Center : Align.Start;

    // The children of a stack: null children are ignored (for "condition ? Text(…) : null") and groups (ForEach, Group)
    // are unfolded in place (see Unfold).
    private static View[] Flatten(IEnumerable<View?> children) => [.. children.SelectMany(Expand)];

    private static IEnumerable<View> Expand(View? view) => view switch
    {
        null => [],
        GroupView group => Unfold(group),
        _ => [view],
    };
}
