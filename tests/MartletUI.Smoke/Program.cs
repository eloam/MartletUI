// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Reflection;
using TodoDemo.App;

namespace MartletUI.Smoke;

/// <summary>
/// Runs the sample app in a real window, while a background thread checks it and measures its memory.
/// </summary>
internal static class Program
{
    internal const int Success = 0;
    internal const int Failure = 1;

    /// <summary>
    /// Runs the sample app and its checks.
    /// </summary>
    /// <param name="args">The folder where the image and the report are written (the current folder by default).</param>
    /// <returns>0 if every check passed, 1 otherwise.</returns>
    private static int Main(string[] args)
    {
        string output = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
        Directory.CreateDirectory(output);
        var run = new SmokeRun(output);
        var driver = new Thread(run.Drive) { IsBackground = true, Name = "Smoke driver" };
        driver.Start();

        // The entry point of the sample, with its own configuration, as when it runs on its own. This thread is not a
        // single-threaded apartment: on Windows, MartletApp.Run starts the user interface on a thread of its own.
        MethodInfo entryPoint = typeof(TodoApp).Assembly.EntryPoint
            ?? throw new InvalidOperationException("The sample app has no entry point.");
        object?[]? arguments = entryPoint.GetParameters().Length == 0 ? null : [Array.Empty<string>()];
        entryPoint.Invoke(null, arguments);

        driver.Join();
        return run.Succeeded ? Success : Failure;
    }
}
