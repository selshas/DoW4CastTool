using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Keeps the left and right mouse buttons from the game while the mod uses them: disables the game's input actions bound to them.
/// The rest of the input (e.g. the camera's keys and wheel) still reaches the game. The buttons can still be read from Mouse.current.
/// The UI's own click actions stay enabled, so the mod's UI takes clicks.
/// </summary>
public class InputGate
{
    private readonly GameObject blocker; // Transparent, behind the rest of the mod's UI: clicks stop here instead of at the game's UI.
    private readonly List<InputAction> blockedActions = new List<InputAction>();

    private bool closed;

    public InputGate(Transform uiRoot)
    {
        var image = new GameObject("ClickBlocker").AddComponent<Image>();
        image.color = Color.clear;

        var rectTransform = image.rectTransform;
        rectTransform.SetParent(uiRoot, false);
        rectTransform.SetAsFirstSibling();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        blocker = image.gameObject;
        blocker.SetActive(false);

        return;
    }

    /// <summary>
    /// Closes or opens the gate. Nothing when it already is.
    /// </summary>
    public void SetClosed(bool closed)
    {
        if (this.closed == closed)
            return;

        this.closed = closed;
        blocker.SetActive(closed);
        if (closed)
            DisableGameActions();
        else
            EnableGameActions();

        return;
    }

    /// <summary>
    /// Returns whether a click at the screen position hits the blocker: no element of the mod's UI is over it.
    /// </summary>
    public bool IsOnBlocker(Vector2 screenPos)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null)
            return true;

        var pointer = new PointerEventData(eventSystem)
        {
            position = screenPos,
        };
        var results = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
        eventSystem.RaycastAll(pointer, results); // The topmost first.

        return (results.Count > 0) && (results[0].gameObject == blocker);
    }

    /// <summary>
    /// Disables the game's enabled actions on the mouse buttons.
    /// </summary>
    private void DisableGameActions()
    {
        var uiActions = GetUIClickActions();
        foreach (var action in InputSystem.ListEnabledActions())
        {
            if (IsOnMouseButton(action) && !uiActions.Contains(action.Pointer))
                blockedActions.Add(action);
        }

        blockedActions.ForEach(action => action.Disable());

        return;
    }

    /// <summary>
    /// Enables the disabled actions again.
    /// </summary>
    private void EnableGameActions()
    {
        blockedActions.ForEach(action => action.Enable());
        blockedActions.Clear();

        return;
    }

    /// <summary>
    /// Returns whether the action is bound to the left or right mouse button, alone or with others (e.g. in a key combination).
    /// </summary>
    private static bool IsOnMouseButton(InputAction action)
    {
        var controls = action.controls;
        for (var i = 0; i < controls.Count; i++)
        {
            var control = controls[i];
            if (control.device.TryCast<Mouse>() == null)
                continue;

            if (control.name == "leftButton" || control.name == "rightButton")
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
