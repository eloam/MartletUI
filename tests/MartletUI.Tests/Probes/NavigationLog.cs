// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Tests.Probes;

/// <summary>
/// Records what the screens of a navigation stack did, in order: appeared, disappeared, started or cancelled a task.
/// </summary>
public sealed class NavigationLog
{
    private readonly List<string> _lines = [];

    public IReadOnlyList<string> Lines => _lines;

    public void Add(string line) => _lines.Add(line);

    public void Clear() => _lines.Clear();

    public override string ToString() => string.Join(", ", _lines);
}
