// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace MartletUI.Hosting;

/// <summary>
/// Sends the errors that an application does not catch to the handlers of the application, else to its logging, else
/// to the standard error output and the debugger.
/// </summary>
/// <param name="handlers">The handlers given to <see cref="MartletAppBuilder.OnError"/>.</param>
/// <param name="logger">The logger of the application, or <see langword="null"/> if it has no logging.</param>
internal sealed partial class ErrorReporter(IReadOnlyList<Action<Exception>> handlers, ILogger? logger)
{
    // The category of the errors in the logging of the application.
    public const string LoggerCategory = "MartletUI";

    /// <summary>
    /// Reports an error.
    /// </summary>
    /// <param name="error">The exception.</param>
    public void Report(Exception error)
    {
        if (handlers.Count == 0)
        {
            if (logger is not null)
            {
                LogUnhandled(logger, error);
            }
            else
            {
                WriteToStandardError(error);
            }

            return;
        }

        foreach (Action<Exception> handler in handlers)
        {
            try
            {
                handler(error);
            }
            catch (Exception failure)
            {
                WriteToStandardError(new AggregateException("The error handler of the application threw an exception.", error, failure));
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "An action or a view threw an exception that the application does not catch.")]
    private static partial void LogUnhandled(ILogger logger, Exception error);

    /// <summary>
    /// Writes an error to the standard error output and to the debugger, with the prefix of the framework.
    /// </summary>
    /// <param name="error">The exception.</param>
    public static void WriteToStandardError(Exception error)
    {
        string message = $"[Martlet] Unhandled exception: {error}";
        Console.Error.WriteLine(message);
        Debug.WriteLine(message);
    }
}
