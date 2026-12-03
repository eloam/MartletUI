// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace PackageConsumer;

/// <summary>
/// Represents a service of the application, given to the root by dependency injection.
/// </summary>
public sealed class Greeting
{
    /// <summary>
    /// Says hello to someone.
    /// </summary>
    /// <param name="name">The name of the person, or an empty string.</param>
    /// <returns>The greeting.</returns>
    public string To(string name) => name.Length == 0 ? "Hello!" : $"Hello, {name}!";
}
