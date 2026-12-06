// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Widgets;

/// <summary>
/// Builds the rows of a list that Avalonia realizes, and releases those whose containers it recycles.
/// </summary>
internal interface IRowRealizer
{
    /// <summary>
    /// Builds a row in the container that Avalonia realized for it.
    /// </summary>
    /// <param name="container">The container of the row.</param>
    /// <param name="row">The item of the list that the container shows.</param>
    public void Realize(RowHost container, object row);

    /// <summary>
    /// Releases the row of a container that Avalonia recycles.
    /// </summary>
    /// <param name="container">The container of the row.</param>
    public void Recycle(RowHost container);
}
