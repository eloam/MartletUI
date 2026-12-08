// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.State;

/// <summary>
/// Represents what an action of the user interface receives from the host that runs it: where its errors go, and the
/// token cancelled when the window closes.
/// </summary>
/// <remarks>
/// Neither references the host: an async action that runs on after its window closed does not keep the window in memory.
/// </remarks>
/// <param name="Report">The function that reports an error of the action to the error handler of the application.</param>
/// <param name="Cancellation">The token cancelled when the window that runs the action closes.</param>
internal readonly record struct ActionContext(Action<Exception> Report, CancellationToken Cancellation);
