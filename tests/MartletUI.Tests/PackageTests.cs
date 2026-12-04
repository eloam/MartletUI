// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;

namespace MartletUI.Tests;

/// <summary>
/// The packages that the framework and its tests take from NuGet.
/// </summary>
public class PackageTests
{
    // Mixed versions of Avalonia fail every headless test at cleanup, which 'dotnet test' does not count as a failure: this
    // test opens no window, so it fails instead. The packages of one release of Avalonia are built from one commit, which
    // their product version gives after '+' (Avalonia.DesignerSupport keeps a version of its own, 0.7.0).
    [Fact]
    public void Assemblies_of_Avalonia_are_built_from_one_commit()
    {
        FileVersionInfo[] assemblies =
        [
            .. Directory.GetFiles(AppContext.BaseDirectory, "Avalonia*.dll")
                .Order(StringComparer.Ordinal)
                .Select(FileVersionInfo.GetVersionInfo),
        ];
        string[] versions = [.. assemblies.Select(file => $"{Path.GetFileNameWithoutExtension(file.FileName)} {file.ProductVersion}")];

        Assert.NotEmpty(assemblies);
        Assert.True(
            assemblies.Select(file => SourceRevision(file.ProductVersion)).Distinct().Count() == 1,
            $"The assemblies of Avalonia come from different releases; give every Avalonia package the same version in Directory.Packages.props: {string.Join(", ", versions)}.");
    }

    private static string? SourceRevision(string? productVersion) =>
        productVersion?.IndexOf('+', StringComparison.Ordinal) is int plus and >= 0 ? productVersion[(plus + 1)..] : productVersion;
}
