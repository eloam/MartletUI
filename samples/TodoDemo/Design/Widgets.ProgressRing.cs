// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

namespace TodoDemo.Design;

/// <content>
/// Provides the progress ring.
/// </content>
public static partial class Widgets
{
    /// <summary>
    /// Creates a custom control: a ring drawn with <c>Canvas</c>, with the percentage layered over it with <c>ZStack</c>.
    /// </summary>
    /// <param name="done">The number of completed items.</param>
    /// <param name="total">The number of items.</param>
    /// <param name="size">The width and height of the ring.</param>
    /// <returns>The progress ring.</returns>
    public static View ProgressRing(int done, int total, float size = 40)
    {
        float progress = total == 0 ? 0 : (float)done / total;
        return ZStack(
            Canvas(drawing =>
            {
                const float thickness = 4;
                Point center = drawing.Bounds.Center;
                float radius = (drawing.Bounds.CenteredSquare().Width / 2) - (thickness / 2);
                drawing.StrokeCircle(center, radius, ColorRole.Border, thickness);
                drawing.Arc(center, radius, -90, 360 * progress, progress >= 1 ? DemoThemes.Success : ColorRole.Accent, thickness);
            }).Size(size, size),
            Text($"{Math.Round(progress * 100)}%").FontSize(size / 4).Bold());
    }
}
