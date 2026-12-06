// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using System.Diagnostics;

namespace MartletUI.Smoke;

/// <summary>
/// Represents the memory of the process at one moment.
/// </summary>
/// <param name="ManagedBytes">The size of the managed heap after a full collection, in bytes.</param>
/// <param name="WorkingSetBytes">The physical memory used by the process, in bytes: the managed heap, the runtime,
/// Skia, the fonts and the native windowing.</param>
internal readonly record struct MemorySample(long ManagedBytes, long WorkingSetBytes)
{
    /// <summary>
    /// Measures the memory of the process now.
    /// </summary>
    /// <remarks>
    /// A full collection runs first, so that the managed heap holds only what is still in use.
    /// </remarks>
    /// <returns>The memory of the process.</returns>
    public static MemorySample Take()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var process = Process.GetCurrentProcess();
        return new MemorySample(GC.GetTotalMemory(forceFullCollection: true), process.WorkingSet64);
    }
}
