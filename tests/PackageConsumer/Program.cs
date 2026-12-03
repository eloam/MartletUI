// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using PackageConsumer;

// No using to write: the build rules of the packages import the namespaces of the framework and the dependency
// injection of .NET.
MartletApp.Run<ConsumerApp>(app =>
{
    app.Window.Title = "Martlet package consumer";
    app.Services.AddSingleton<Greeting>();
});
