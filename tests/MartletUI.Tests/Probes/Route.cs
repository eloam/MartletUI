// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Tests.Probes;

/// <summary>
/// The screens of the navigation tests, pushed by value: a hierarchy whose kinds are drawn by the destination of their
/// type or of a base type.
/// </summary>
public abstract record Route
{
    /// <summary>
    /// An item, drawn by its own destination.
    /// </summary>
    /// <param name="Name">The name of the item.</param>
    public sealed record Item(string Name) : Route;

    /// <summary>
    /// A project, drawn by the destination of <see cref="Route"/> unless the stack has its own.
    /// </summary>
    /// <param name="Name">The name of the project.</param>
    public sealed record Project(string Name) : Route;

    /// <summary>
    /// The screens of an area, drawn together by the destination of <see cref="Area"/>.
    /// </summary>
    public abstract record Area : Route;

    /// <summary>
    /// A report, two levels below <see cref="Route"/>.
    /// </summary>
    /// <param name="Name">The name of the report.</param>
    public sealed record Report(string Name) : Area;
}
