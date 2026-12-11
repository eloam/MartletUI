// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Design;

/// <summary>
/// Provides the icons of the sample.
/// </summary>
public static class DemoIcons
{
    /// <summary>
    /// A trash can.
    /// </summary>
    public static readonly Svg Trash = new("""
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
          <path d="M4 6h16M9 6V3h6v3M6 6l1 15h10l1-15M10 10.5v6M14 10.5v6"/>
        </svg>
        """);
}
