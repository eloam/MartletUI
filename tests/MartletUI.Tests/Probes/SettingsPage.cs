// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Tests.Probes;

/// <summary>
/// A page of settings, pushed by value.
/// </summary>
/// <param name="Name">The name of the page.</param>
public sealed record SettingsPage(string Name) : IPage;
