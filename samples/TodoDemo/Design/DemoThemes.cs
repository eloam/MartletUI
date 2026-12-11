// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Design;

/// <summary>
/// Provides the theme catalog of the sample: the Standard family (the Light and Dark themes of the framework) and the
/// homemade Sable family (<see cref="SableTheme"/>).
/// </summary>
/// <remarks>
/// Each theme gets what the sample uses on top of the standard roles: a <see cref="Success"/> color and button style,
/// a <see cref="Caption"/> text style, and a line below toolbars.
/// </remarks>
public static class DemoThemes
{
    /// <summary>
    /// The name of the family made of the Light and Dark themes of the framework.
    /// </summary>
    public const string StandardFamily = "Standard";

    /// <summary>
    /// The name of the homemade family.
    /// </summary>
    public const string SableFamily = "Sable";

    /// <summary>
    /// The name of the color and of the button style that the sample adds to each theme.
    /// </summary>
    public const string Success = "success";

    /// <summary>
    /// The name of the text style that the sample adds to each theme.
    /// </summary>
    public const string Caption = "caption";

    /// <summary>
    /// The light theme of the framework, with the additions of the sample.
    /// </summary>
    public static readonly Theme Light = Theme.Light.WithDemoExtras(success: "#16A34A");

    /// <summary>
    /// The dark theme of the framework, with the additions of the sample.
    /// </summary>
    public static readonly Theme Dark = Theme.Dark.WithDemoExtras(success: "#22C55E");

    /// <summary>
    /// Creates the catalog of a window. The first family dresses the application by default; views choose the others
    /// by name: <c>.Theme(DemoThemes.SableFamily)</c>.
    /// </summary>
    /// <returns>The catalog of the Standard and Sable families.</returns>
    public static Themes Create() => new()
    {
        { StandardFamily, Light, Dark },
        { SableFamily, SableTheme.Light, SableTheme.Night },
    };

    /// <summary>
    /// Adds to a theme what the sample uses on top of the standard roles.
    /// </summary>
    /// <param name="theme">The theme.</param>
    /// <param name="success">The color of the <see cref="Success"/> role and button style.</param>
    /// <returns>The theme with the additions of the sample.</returns>
    internal static Theme WithDemoExtras(this Theme theme, Color success) => theme
        .WithColor(Success, success)
        .WithButtonStyle(Success, new ButtonVariant(Background: Success, Foreground: ColorRole.OnAccent))
        .WithTextStyle(Caption, size: 12)
        .WithToolbar(bar => bar with { Standard = bar.Standard with { BorderColor = ColorRole.Border } });
}
