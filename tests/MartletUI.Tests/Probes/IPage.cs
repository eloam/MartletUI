// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Tests.Probes;

/// <summary>
/// A page of settings, whose screens are drawn by the destination of the interface.
/// </summary>
public interface IPage
{
    /// <summary>
    /// Gets the name of the page.
    /// </summary>
    public string Name { get; }
}
