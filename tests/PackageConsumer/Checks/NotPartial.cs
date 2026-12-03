// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace PackageConsumer.Checks;

/// <summary>
/// Represents a component with a state property that is not partial: the analyzers of the package must report it
/// (MVU001), which proves that they run in an application built from the packages.
/// </summary>
public sealed partial class NotPartial : Component
{
    /// <inheritdoc/>
    public override View Body => Text($"{Count}");

    [State] private int Count { get; set; }
}
