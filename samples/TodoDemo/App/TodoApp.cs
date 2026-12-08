// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.App;

/// <summary>
/// Represents the root of the sample: it lays out the menu bar, then a navigation stack whose root screen shows the
/// header and the cards, in the chosen theme; a task opens in a screen of its own.
/// </summary>
/// <remarks>
/// The root receives the shared state (the settings, the tasks) from the services of the application, creates the
/// components once, and gives each component what it needs. Each component keeps its own state as long as the root
/// displays it. The path of the stack is the state of the root, which the task list writes to open a task.
/// </remarks>
public sealed partial class TodoApp : Component
{
    private readonly AppSettings _settings;
    private readonly TaskStore _tasks;
    private readonly AppMenu _menu;
    private readonly Header _header;
    private readonly AboutCard _about;
    private readonly CounterCard _counter = new();
    private readonly TodoList _todos;

    /// <summary>
    /// Initializes a new instance of the <see cref="TodoApp"/> class.
    /// </summary>
    /// <param name="settings">The look chosen by the user.</param>
    /// <param name="tasks">The tasks of the application.</param>
    public TodoApp(AppSettings settings, TaskStore tasks)
    {
        _settings = settings;
        _tasks = tasks;
        _menu = new AppMenu(settings, tasks, Bind.ShowCounter, Bind.ShowAbout);
        _header = new Header(settings);
        _about = new AboutCard(Bind.ShowAbout);
        _todos = new TodoList(tasks, Path);
    }

    /// <summary>
    /// Gets the tasks opened above the cards, the last one on top.
    /// </summary>
    public StateList<Todo> Path { get; } = [];

    /// <inheritdoc/>
    public override View Body =>
        VStack(
                _menu,
                // A task opens above the cards, which come back as they were left; Alt+← or the bar goes back.
                NavigationStack(
                    Path,
                    // The cards scroll below the menu bar when the window is too short; their padding scrolls with them.
                    ScrollView(
                        VStack(() =>
                            {
                                // A component is not a statement: Show adds it to the block.
                                Show(_header);
                                if (ShowAbout)
                                    Show(_about);
                                if (ShowCounter)
                                    Show(_counter);
                                Show(_todos);
                            })
                            .Spacing(16)
                            .Padding(24)),
                    todo => new TaskScreen(todo, _tasks, Path)))
            .Spacing(0)
            .Background(ColorRole.Page)
            // The whole screen in the chosen family…
            .Theme(_settings.ThemeName)
            // …in light, in dark, or following the system…
            .ColorScheme(_settings.Scheme)
            // …at the zoom of the settings, which Ctrl + / Ctrl − / Ctrl 0 and the View menu write.
            .Zoom(_settings.Bind.Zoom);

    [State] private partial bool ShowCounter { get; set; } = true;

    [State] private partial bool ShowAbout { get; set; }
}
