// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Reflection;
using Avalonia.Headless.XUnit;
using MartletUI.Hosting;

namespace MartletUI.Tests;

/// <summary>
/// The application as the system sees it: its name.
/// </summary>
public class ApplicationTests
{
    [Fact]
    public void The_name_of_the_application_is_its_product_name_by_default() =>
        Assert.Equal(
            Assembly.GetEntryAssembly()!.GetCustomAttribute<AssemblyProductAttribute>()!.Product,
            new WindowOptions().ApplicationName);

    [AvaloniaFact]
    public void The_application_takes_the_name_of_its_options()
    {
        var application = new MartletApplication(name: "Martlet Todo");

        application.Initialize();

        Assert.Equal("Martlet Todo", application.Name);
    }
}
