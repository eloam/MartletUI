// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Reflection;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit.v3;

[assembly: MartletUI.Tests.WindowlessTestGuard]

namespace MartletUI.Tests;

/// <summary>
/// Fails a test without a window (<c>[Fact]</c>, <c>[Theory]</c>) that creates an Avalonia object.
/// </summary>
/// <remarks>
/// <para>
/// Every Avalonia object takes the dispatcher of the thread that creates it, and creates one if the thread has none.
/// Before each headless test, the headless session resets the dispatchers, and the first dispatcher created after that
/// becomes the dispatcher of the user interface thread. A test without a window runs on a worker of xUnit, in parallel
/// with the headless tests: if it creates an Avalonia object at that moment, its worker takes the place of the thread
/// of the session, and the next headless test fails at cleanup ("The calling thread cannot access this object because
/// a different thread owns it"), on another test than the one at fault and only now and then.
/// </para>
/// <para>
/// The guard makes this mistake fail at once and every time, on the test at fault: after a test without a window, it
/// checks that the test did not give its thread a dispatcher. It notes the dispatcher of the thread before the test,
/// so that a later test on the same worker is not blamed for it. The guard only reads the dispatcher of a thread and
/// never creates one. A test that creates an Avalonia object (a control, a menu item, a brush) is an
/// <c>[AvaloniaFact]</c> or an <c>[AvaloniaTheory]</c>, which runs it on the thread of the headless session.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly)]
internal sealed class WindowlessTestGuardAttribute : BeforeAfterTestAttribute
{
    /// <summary>
    /// Gets or sets the dispatcher that the thread of the test had before it (<see langword="null"/>: none).
    /// </summary>
    [field: ThreadStatic]
    private static Dispatcher? Existing { get; set; }

    /// <summary>
    /// Notes the dispatcher of the thread before the test.
    /// </summary>
    /// <param name="methodUnderTest">The method of the test.</param>
    /// <param name="test">The test.</param>
    public override void Before(MethodInfo methodUnderTest, IXunitTest test) =>
        Existing = Dispatcher.FromThread(Thread.CurrentThread);

    /// <summary>
    /// Fails a test without a window that gave its thread a dispatcher.
    /// </summary>
    /// <param name="methodUnderTest">The method of the test.</param>
    /// <param name="test">The test.</param>
    /// <exception cref="InvalidOperationException">The test has no window but created an Avalonia object.</exception>
    public override void After(MethodInfo methodUnderTest, IXunitTest test)
    {
        bool headless = methodUnderTest.IsDefined(typeof(AvaloniaFactAttribute))
            || methodUnderTest.IsDefined(typeof(AvaloniaTheoryAttribute));
        var created = Dispatcher.FromThread(Thread.CurrentThread);
        if (!headless && created is not null && created != Existing)
        {
            throw new InvalidOperationException(
                $"The test '{test.TestDisplayName}' has no window but created an Avalonia object. "
                + "Mark it '[AvaloniaFact]'.");
        }
    }
}
