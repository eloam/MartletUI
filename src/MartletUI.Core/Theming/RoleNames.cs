// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Theming;

/// <summary>
/// Finds the built-in color, text style or button style that has a name, among those that a theme adds by name.
/// </summary>
internal static class RoleNames
{
    /// <summary>
    /// Finds the built-in value that has a name.
    /// </summary>
    /// <remarks>
    /// Only a name counts, unlike with <see cref="Enum.TryParse{TEnum}(string, bool, out TEnum)"/>, which also reads
    /// numbers: a theme can add a color named <c>500</c>.
    /// </remarks>
    /// <typeparam name="T">The type of the built-in values.</typeparam>
    /// <param name="name">The name, case-insensitive.</param>
    /// <param name="value">The value that has this name.</param>
    /// <returns><see langword="true"/> if a value has this name; otherwise, <see langword="false"/>.</returns>
    public static bool TryFind<T>(string name, out T value)
        where T : struct, Enum =>
        Enum.TryParse(name, ignoreCase: true, out value)
            && string.Equals(Enum.GetName(value), name, StringComparison.OrdinalIgnoreCase);
}
