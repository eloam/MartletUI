// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.App;

/// <summary>
/// Represents the header: the title, and the pickers of the theme family and of the color scheme.
/// </summary>
/// <param name="settings">The look chosen by the user, which the pickers change.</param>
public sealed class Header(AppSettings settings) : Component
{
    /// <inheritdoc/>
    public override View Body =>
        VStack(
                HStack(
                        Text("Martlet").Font(TextStyle.Title),
                        // The row takes the whole width: the pickers go to the right.
                        Spacer(),
                        // The families are read from the catalog: adding one adds it here.
                        Segmented(settings.Bind.ThemeName, [.. Themes.Families.Select(family => (family.Name, family.Name))]),
                        Segmented(settings.Bind.Scheme,
                            ("System", null), ("Light", ColorScheme.Light), ("Dark", ColorScheme.Dark)))
                    .Spacing(12),
                Text("Declarative C# UI, no XAML, rendered by Avalonia").Foreground(ColorRole.TextMuted))
            .Spacing(2);
}
