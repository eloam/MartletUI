// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Controls;

namespace MartletUI.Panels;

/// <summary>
/// Represents the panel of <c>VStack</c> and <c>HStack</c>, with the rules of SwiftUI.
/// </summary>
/// <remarks>
/// Each child takes its natural size on the axis of the stack; the remaining space goes to the children that stretch
/// (<c>Spacer()</c>, <c>.Grow()</c>, <c>.FillWidth()</c>) in proportion to their share. A child that stretches is
/// measured with its share of that space, so it does not ask for more. On the other axis, a child is
/// aligned (start, center, end) or stretched. The wrapper that the reconciler places around the panel draws its
/// background, border, corners and padding.
/// </remarks>
internal sealed class FlexStack : Panel
{
    /// <summary>
    /// Identifies the <see cref="Axis"/> property.
    /// </summary>
    public static readonly StyledProperty<Primitives.Axis> AxisProperty =
        AvaloniaProperty.Register<FlexStack, Primitives.Axis>(nameof(Axis), Primitives.Axis.Vertical);

    /// <summary>
    /// Identifies the <see cref="Spacing"/> property.
    /// </summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<FlexStack, double>(nameof(Spacing));

    /// <summary>
    /// Identifies the <see cref="CrossAlign"/> property.
    /// </summary>
    public static readonly StyledProperty<Primitives.Align> CrossAlignProperty =
        AvaloniaProperty.Register<FlexStack, Primitives.Align>(nameof(CrossAlign));

    static FlexStack()
    {
        AffectsMeasure<FlexStack>(AxisProperty, SpacingProperty);
        AffectsArrange<FlexStack>(CrossAlignProperty);
        AffectsParentMeasure<FlexStack>(Flex.ChildProperties);
    }

    /// <summary>
    /// Gets or sets the direction of the stack.
    /// </summary>
    public Primitives.Axis Axis
    {
        get => GetValue(AxisProperty);
        set => SetValue(AxisProperty, value);
    }

    /// <summary>
    /// Gets or sets the space between the children.
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets the alignment of the children on the cross axis.
    /// </summary>
    public Primitives.Align CrossAlign
    {
        get => GetValue(CrossAlignProperty);
        set => SetValue(CrossAlignProperty, value);
    }

    private bool Vertical => Axis == Primitives.Axis.Vertical;

    // The displayed children: a hidden child (a menu bar handed to the system) takes neither space nor spacing.
    private IEnumerable<Control> Shown => Children.Where(child => child.IsVisible);

    /// <summary>
    /// Measures the stack: the sum of the children on the axis of the stack, plus the spacing, and the largest child on
    /// the other axis.
    /// </summary>
    /// <remarks>
    /// A child that does not stretch is measured with an unbounded length: it gives its natural size. A child that
    /// stretches is measured with its share of the length left by the others, as SwiftUI offers the remaining space to
    /// flexible views: a scroll view learns the height it can show, and a text is cut short instead of overflowing.
    /// When the length of the stack is unbounded, so is that share.
    /// </remarks>
    /// <param name="availableSize">The space available to the stack.</param>
    /// <returns>The natural size of the stack.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        double crossAvailable = CrossOf(availableSize);
        Size natural = SizeOf(double.PositiveInfinity, crossAvailable);

        double main = 0;
        double cross = 0;
        double growSum = 0;
        int shown = 0;
        foreach (Control child in Shown)
        {
            shown++;
            if (GrowOf(child) is > 0 and var grow)
            {
                growSum += grow;
                continue;
            }

            child.Measure(natural);
            main += MainOf(child.DesiredSize);
            cross = Math.Max(cross, CrossOf(child.DesiredSize));
        }

        double spacing = Spacing * Math.Max(0, shown - 1);
        if (growSum > 0)
        {
            double remaining = Math.Max(0, MainOf(availableSize) - main - spacing);
            foreach (Control child in Shown)
            {
                if (GrowOf(child) is > 0 and var grow)
                {
                    child.Measure(SizeOf(remaining * grow / growSum, crossAvailable));
                    main += MainOf(child.DesiredSize);
                    cross = Math.Max(cross, CrossOf(child.DesiredSize));
                }
            }
        }

        return SizeOf(main + spacing, cross);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        double mainAvailable = MainOf(finalSize);
        double crossAvailable = CrossOf(finalSize);

        double fixedSum = 0;
        double growSum = 0;
        foreach (Control child in Shown)
        {
            fixedSum += MainOf(child.DesiredSize);
            growSum += GrowOf(child);
        }

        double spacing = Spacing * Math.Max(0, Shown.Count() - 1);
        double remaining = Math.Max(0, mainAvailable - fixedSum - spacing);

        double position = 0;
        foreach (Control child in Shown)
        {
            double grow = GrowOf(child);
            double main = MainOf(child.DesiredSize) + (grow > 0 ? remaining * grow / growSum : 0);
            bool fillCross = Vertical ? Flex.GetFillWidth(child) : Flex.GetFillHeight(child);
            (double offset, double cross) = Flex.Place(
                crossAvailable,
                CrossOf(child.DesiredSize),
                fillCross,
                Flex.GetSelfAlign(child) ?? CrossAlign);

            (double start, double length) = Flex.GetCentered(child)
                ? Centered(mainAvailable, position, main, MainOf(child.DesiredSize))
                : (position, main);
            child.Arrange(Vertical
                ? new Rect(offset, start, cross, length)
                : new Rect(start, offset, length, cross));
            position += main + Spacing;
        }

        return finalSize;
    }

    // The place of a child at its natural length, in the middle of the stack or as near as its share of the space allows.
    private static (double Start, double Length) Centered(double available, double position, double share, double natural)
    {
        // Not Math.Clamp: when the child takes its whole share, the rounding can put the end before the start.
        double length = Math.Min(natural, share);
        double start = Math.Min((available - length) / 2, position + share - length);
        return (Math.Max(start, position), length);
    }

    private double MainOf(Size size) => Vertical ? size.Height : size.Width;

    private double CrossOf(Size size) => Vertical ? size.Width : size.Height;

    private Size SizeOf(double main, double cross) => Vertical ? new Size(cross, main) : new Size(main, cross);

    // A child that fills the axis of the stack without a declared share receives one.
    private double GrowOf(Control child)
    {
        if (Flex.GetGrow(child) is > 0 and var grow)
        {
            return grow;
        }

        return (Vertical ? Flex.GetFillHeight(child) : Flex.GetFillWidth(child)) ? 1 : 0;
    }
}
