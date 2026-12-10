// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using MartletUI.Widgets;

namespace MartletUI.Hosting;

/// <summary>
/// Recognizes the inputs that go back in a navigation stack, and finds the stack that goes back.
/// </summary>
/// <remarks>
/// <para>
/// The back keys are the back gestures of the platform (<see cref="PlatformHotkeyConfiguration.Back"/>, Alt+← on every
/// desktop), and Cmd+[ on macOS, as in Finder, Safari and Xcode, which Avalonia does not have. A key that the focused
/// text field uses (Option+← moves the caret by a word on macOS) stays with the field.
/// </para>
/// <para>
/// Avalonia raises <c>TopLevel.BackRequested</c> for the same inputs, but before any control receives them, without
/// saying whether a key or the mouse raised it: going back there would take Option+← from the fields. The host reads the
/// keys and the back button of the mouse itself.
/// </para>
/// </remarks>
internal static class BackNavigation
{
    private static readonly KeyGesture s_macOSBack = new(Key.OemOpenBrackets, KeyModifiers.Meta);

    /// <summary>
    /// Determines whether a key goes back.
    /// </summary>
    /// <param name="e">The key pressed.</param>
    /// <param name="hotkeys">The shortcuts of the platform, or <see langword="null"/> if they are unknown.</param>
    /// <returns><see langword="true"/> if the key is a back gesture of the platform, or Cmd+[ on macOS.</returns>
    public static bool IsBackKey(KeyEventArgs e, PlatformHotkeyConfiguration? hotkeys) =>
        hotkeys?.Back.Any(gesture => gesture.Matches(e)) == true || (OperatingSystem.IsMacOS() && s_macOSBack.Matches(e));

    /// <summary>
    /// Determines whether a press of the pointer is the back button of the mouse.
    /// </summary>
    /// <param name="e">The press of the pointer.</param>
    /// <returns><see langword="true"/> if the back button of the mouse was pressed.</returns>
    public static bool IsBackButton(PointerPressedEventArgs e) =>
        e.GetCurrentPoint(null).Properties.PointerUpdateKind == PointerUpdateKind.XButton1Pressed;

    /// <summary>
    /// Finds the stack that goes back: the innermost visible stack that can, the one that holds the focus when several
    /// can.
    /// </summary>
    /// <remarks>
    /// A stack in a covered screen is hidden, so it never goes back; a stack whose screens can go back wins over the
    /// stack that shows it.
    /// </remarks>
    /// <param name="root">The visual that holds the stacks: the content of the window.</param>
    /// <param name="focused">The element that has the focus, or <see langword="null"/>.</param>
    /// <returns>The stack, or <see langword="null"/> if no visible stack can go back.</returns>
    public static MartletNavigationStack? Target(Visual root, IInputElement? focused) =>
        Innermost(root, focused, stack => stack.Back is not null);

    /// <summary>
    /// Finds the stack of an action declared outside any stack (a menu item, a shortcut of the window): the innermost
    /// visible stack, whether it can go back or not, the one that holds the focus of two side by side.
    /// </summary>
    /// <param name="root">The visual that holds the stacks: the content of the window.</param>
    /// <param name="focused">The element that has the focus, or <see langword="null"/>.</param>
    /// <returns>The stack, or <see langword="null"/> if no stack is visible.</returns>
    public static MartletNavigationStack? Nearest(Visual root, IInputElement? focused) =>
        Innermost(root, focused, stack => stack.Handle is not null);

    // The innermost of the visible stacks that qualify: a stack that shows another one qualifying gives way to it. Of
    // several, the one that holds the focus, else the first.
    private static MartletNavigationStack? Innermost(Visual root, IInputElement? focused, Func<MartletNavigationStack, bool> qualifies)
    {
        List<MartletNavigationStack> candidates =
        [
            .. root.GetVisualDescendants().OfType<MartletNavigationStack>().Where(s => qualifies(s) && s.IsEffectivelyVisible),
        ];
        List<MartletNavigationStack> innermost =
            [.. candidates.Where(stack => !candidates.Any(other => stack.IsVisualAncestorOf(other)))];
        return innermost.FirstOrDefault(stack => focused is Visual visual && stack.IsVisualAncestorOf(visual))
            ?? innermost.FirstOrDefault();
    }
}
