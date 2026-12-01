// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.App;

/// <summary>
/// Represents the root of the sample: it lays out the menu bar, the header and the cards, in the chosen theme.
/// </summary>
/// <remarks>
/// The root creates the shared state (the settings, the tasks) and the components, once, and gives each component what
/// it needs. Each component keeps its own state as long as the root displays it.
/// </remarks>
public sealed partial class TodoApp : Component
{
    private readonly AppSettings _settings = new();
    private readonly TaskStore _tasks = new();
    private readonly AppMenu _menu;
    private readonly Header _header;
    private readonly AboutCard _about;
    private readonly CounterCard _counter = new();
    private readonly TodoList _todos;

    /// <summary>
    /// Initializes a new instance of the <see cref="TodoApp"/> class.
    /// </summary>
    public TodoApp()
    {
        _menu = new AppMenu(_settings, _tasks, Bind.ShowCounter, Bind.ShowAbout);
        _header = new Header(_settings);
        _about = new AboutCard(Bind.ShowAbout);
        _todos = new TodoList(_tasks);
    }

    /// <inheritdoc/>
    public override View Body =>
        VStack(
                _menu,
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
                    .Padding(24))
            .Spacing(0)
            .Background(ColorRole.Page)
            // The whole screen in the chosen family…
            .Theme(_settings.ThemeName)
            // …in light, in dark, or following the system.
            .ColorScheme(_settings.Scheme);

    [State] private partial bool ShowCounter { get; set; } = true;

    [State] private partial bool ShowAbout { get; set; }
}
