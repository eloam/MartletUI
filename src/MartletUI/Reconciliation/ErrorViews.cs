// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Globalization;
using MartletUI.Theming;
using MartletUI.Views;

namespace MartletUI.Reconciliation;

/// <summary>
/// Provides the view that replaces a view whose code throws, while errors are shown in the window.
/// </summary>
internal static class ErrorViews
{
    /// <summary>
    /// Describes an exception: its type, its message, and the place in the code that threw it.
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <param name="theme">The theme of the view that threw it.</param>
    /// <returns>The view of the error.</returns>
    public static View Describe(Exception exception, Theme theme)
    {
        ErrorTheme look = theme.Error;
        StackView error = Ui.VStack(
                Ui.Text(exception.GetType().Name).Font(TextStyle.Headline).Foreground(look.Title),
                Ui.Text(exception.Message),
                LocationOf(exception) is { } location ? Ui.Text(location).Font(TextStyle.Small).Foreground(look.Location) : null)
            .Spacing(look.Spacing)
            .Background(look.Background)
            .Border(look.BorderColor, look.BorderWidth)
            .Radius(look.Radius);
        return error with { Padding = look.Padding };
    }

    // The first place of the stack trace that has a source file: the code of the application, built with its symbols.
    private static string? LocationOf(Exception exception) =>
        new StackTrace(exception, fNeedFileInfo: true).GetFrames()
            .FirstOrDefault(frame => frame.GetFileName() is not null) is { } frame
            ? string.Create(CultureInfo.InvariantCulture, $"{Path.GetFileName(frame.GetFileName())}, line {frame.GetFileLineNumber()}")
            : null;
}
