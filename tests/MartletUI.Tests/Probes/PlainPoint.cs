// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Tests.Probes;

/// <summary>
/// A structure without an identifier and without <c>ToString</c>: every value has the same text, the name of its type.
/// </summary>
/// <param name="x">The coordinate.</param>
public readonly struct PlainPoint(int x)
{
    public int X { get; } = x;
}
