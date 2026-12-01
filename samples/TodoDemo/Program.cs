// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

MartletApp.Run<TodoApp>(app =>
{
    app.Themes = DemoThemes.Create();
    app.Window.Title = "Martlet — Todo";
    app.Window.Width = 560;
    app.Window.Height = 720;

    // The shared state of the sample: the root receives it in its constructor.
    app.Services.AddSingleton<AppSettings>();
    app.Services.AddSingleton<TaskStore>();
});
