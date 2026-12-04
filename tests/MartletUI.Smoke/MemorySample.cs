// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace MartletUI.Smoke;

/// <summary>
/// Represents the memory of the process at one moment.
/// </summary>
/// <param name="ManagedBytes">The size of the managed heap after a full collection, in bytes.</param>
/// <param name="WorkingSetBytes">The physical memory used by the process, in bytes: the managed heap, the runtime,
/// Skia, the fonts and the native windowing.</param>
internal readonly record struct MemorySample(long ManagedBytes, long WorkingSetBytes);
