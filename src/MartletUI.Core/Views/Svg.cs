// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace MartletUI.Views;

/// <summary>
/// Represents an SVG icon, drawn in the color of the text around it.
/// </summary>
/// <remarks>
/// The icon has a single color: the colors of the SVG only tell what is painted, <c>none</c> being the absence of one.
/// Its shapes are drawn (<c>path</c>, <c>circle</c>, <c>ellipse</c>, <c>rect</c>, <c>line</c>, <c>polyline</c> and
/// <c>polygon</c>), filled or as lines, alone or in groups; anything else is ignored, such as texts, images, masks and
/// style sheets.
/// </remarks>
/// <example>
/// <code>
/// public static class Icons
/// {
///     public static readonly Svg Plus = new("""
///         &lt;svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"&gt;
///           &lt;path d="M12 5v14M5 12h14"/&gt;
///         &lt;/svg&gt;
///         """);
/// }
/// </code>
/// </example>
/// <param name="Source">The content of the SVG file, from <c>&lt;svg&gt;</c> to <c>&lt;/svg&gt;</c>.</param>
public sealed record Svg([StringSyntax(StringSyntaxAttribute.Xml)] string Source);
