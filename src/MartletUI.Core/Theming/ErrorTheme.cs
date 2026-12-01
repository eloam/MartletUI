// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using MartletUI.Primitives;

namespace MartletUI.Theming;

/// <summary>
/// Represents the look of the error that replaces a view whose code throws, while errors are shown in the window.
/// </summary>
/// <remarks>
/// Errors are shown in the window of an application built in the Debug configuration (see
/// <c>MartletAppBuilder.ShowErrors</c>).
/// </remarks>
public sealed record ErrorTheme
{
    /// <summary>
    /// Gets the standard look of errors.
    /// </summary>
    public static readonly ErrorTheme Default = new();

    /// <summary>
    /// Gets the background of the error.
    /// </summary>
    public ColorValue Background { get; init; } = ColorRole.Surface;

    /// <summary>
    /// Gets the color of the border of the error.
    /// </summary>
    public ColorValue BorderColor { get; init; } = ColorRole.Danger;

    /// <summary>
    /// Gets the thickness of the border of the error.
    /// </summary>
    public float BorderWidth { get; init; } = 2;

    /// <summary>
    /// Gets the corner radius of the error.
    /// </summary>
    public float Radius { get; init; } = 6;

    /// <summary>
    /// Gets the inner spacing of the error.
    /// </summary>
    public Thickness Padding { get; init; } = new(12);

    /// <summary>
    /// Gets the space between the type of the exception, its message and the place that threw it.
    /// </summary>
    public float Spacing { get; init; } = 4;

    /// <summary>
    /// Gets the color of the type of the exception.
    /// </summary>
    public ColorValue Title { get; init; } = ColorRole.Danger;

    /// <summary>
    /// Gets the color of the place in the code that threw the exception.
    /// </summary>
    public ColorValue Location { get; init; } = ColorRole.TextMuted;
}
