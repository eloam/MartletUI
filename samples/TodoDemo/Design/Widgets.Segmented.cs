// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Design;

/// <content>
/// Provides the segmented picker.
/// </content>
public static partial class Widgets
{
    /// <summary>
    /// Creates an exclusive choice among a few options, bound to state.
    /// </summary>
    /// <example>
    /// <code>
    /// Segmented(Bind.Filter, ("All", Filter.All), ("Active", Filter.Active), ("Done", Filter.Done))
    /// </code>
    /// </example>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The binding to the chosen value.</param>
    /// <param name="options">The label and the value of each option.</param>
    /// <returns>The choice.</returns>
    public static View Segmented<T>(Binding<T> value, params (string Label, T Value)[] options)
    {
        T? selected = value.Value;
        return HStack([.. options.Select(option =>
                Button(option.Label, () => value.Set(option.Value))
                    .Style(Equals(option.Value, selected) ? ButtonStyle.Secondary : ButtonStyle.Ghost)
                    .Padding(10, 4)
                    .Font(TextStyle.Small))])
            .Spacing(4)
            .Padding(3)
            .Background(ColorRole.Surface)
            .Border(ColorRole.Border)
            .Radius(8);
    }
}
