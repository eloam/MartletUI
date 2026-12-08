// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MartletUI.Widgets;

/// <summary>
/// Represents the container of a screen of a navigation stack, which the stack hides while another screen covers it.
/// </summary>
/// <remarks>
/// The stack hides this container, never the control of the view: a view whose decorations change gets another root
/// control, which would then be visible below the screen on top. The container also remembers which of its controls had
/// the focus, because Avalonia drops the focus of a control that is hidden and does not give it back.
/// </remarks>
internal sealed class ScreenHost : Decorator
{
    private IInputElement? _focused;

    /// <summary>
    /// Remembers the control of this screen that has the focus, before the screen is covered.
    /// </summary>
    public void RememberFocus()
    {
        IInputElement? focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        _focused = focused is Control control && this.IsVisualAncestorOf(control) ? focused : null;
    }

    /// <summary>
    /// Gives the focus back to the control that had it when the screen was covered, if it is still in the screen.
    /// </summary>
    /// <remarks>
    /// The focus is given after the update, once the screen is visible again.
    /// </remarks>
    public void RestoreFocus()
    {
        if (_focused is not Control focused)
        {
            return;
        }

        _focused = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (IsEffectivelyVisible && this.IsVisualAncestorOf(focused))
            {
                focused.Focus();
            }
        });
    }
}
