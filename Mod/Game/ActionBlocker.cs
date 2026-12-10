using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Keeps some input from the game: disables the game's input actions bound to it. It can still be read from the devices.
/// The game may enable them again by itself (e.g. all of them when its window regains the focus), so it has to be kept each frame.
/// </summary>
public class ActionBlocker
{
    private readonly Func<InputControl, bool> isBlocked;
    private readonly bool sparesUIClicks;

    // By the actions' native pointers: a wrapper of one is not the same object each time.
    private readonly Dictionary<IntPtr, InputAction> blockedActions = new Dictionary<IntPtr, InputAction>();
    private readonly Dictionary<IntPtr, bool> actionsOnBlockedControl = new Dictionary<IntPtr, bool>(); // Found so far: costly to find.

    /// <summary>
    /// Takes which controls to block, and whether clicks on uGUI (the mod's too) still work.
    /// </summary>
    public ActionBlocker(Func<InputControl, bool> isBlocked, bool sparesUIClicks)
    {
        this.isBlocked = isBlocked;
        this.sparesUIClicks = sparesUIClicks;

        return;
    }

    /// <summary>
    /// Keeps the input from the game, or gives it back. Called each frame.
    /// </summary>
    public void SetBlocked(bool blocked)
    {
        if (blocked)
            Block();
        else
            Unblock();

        return;
    }

    /// <summary>
    /// Blocks the enabled actions on the controls, alone or with others (e.g. in a key combination).
    /// </summary>
    private void Block()
    {
        var sparedActions = (sparesUIClicks)
            ? GetUIClickActions()
            : new List<IntPtr>();

        var foundActions = new List<InputAction>();
        foreach (var action in InputSystem.ListEnabledActions())
        {
            if (IsOnBlockedControl(action) && !sparedActions.Contains(action.Pointer))
                foundActions.Add(action);
        }

        foreach (var action in foundActions)
        {
            action.Disable();
            blockedActions[action.Pointer] = action;
        }

        return;
    }

    /// <summary>
    /// Gives the blocked actions back to the game.
    /// </summary>
    private void Unblock()
    {
        foreach (var action in blockedActions.Values)
            action.Enable();

        blockedActions.Clear();

        return;
    }

    /// <summary>
    /// Returns whether the action is bound to a blocked control.
    /// </summary>
    private bool IsOnBlockedControl(InputAction action)
    {
        if (!actionsOnBlockedControl.TryGetValue(action.Pointer, out var isOnBlockedControl))
        {
            isOnBlockedControl = HasBlockedControl(action);
            actionsOnBlockedControl[action.Pointer] = isOnBlockedControl;
        }

        return isOnBlockedControl;
    }

    /// <summary>
    /// Returns whether a blocked control is among the action's.
    /// </summary>
    private bool HasBlockedControl(InputAction action)
    {
        var controls = action.controls;
        for (var i = 0; i < controls.Count; i++)
        {
            if (isBlocked(controls[i]))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Returns the click actions of the game's UI, by their native pointers. Empty when the UI does not use the Input System's module.
    /// </summary>
    private static List<IntPtr> GetUIClickActions()
    {
        var inputModule = EventSystem.current?.currentInputModule?.TryCast<InputSystemUIInputModule>();
        if (inputModule == null)
            return new List<IntPtr>();

        return new[] { inputModule.leftClick, inputModule.rightClick }
            .Where(reference => reference != null && reference.action != null)
            .Select(reference => reference.action.Pointer)
            .ToList();
    }
}
