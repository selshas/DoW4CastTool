using System.Collections.Generic;
using KingArt.UI.Views;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Keeps the input the canvases use from the game while the mod uses it: disables the game's input actions bound to it.
/// The rest of the input (e.g. the camera's keys and wheel) still reaches the game, and so does the left button (the pen) pressed on the game's UI
/// (e.g. its minimap). The right button (the eraser) is the canvases' everywhere. The kept input can still be read from the devices.
/// The UI's own left click action stays enabled, so the mod's UI takes clicks.
/// </summary>
public class InputGate
{
    // The kept keys, by the Input System's names.
    private static readonly HashSet<string> KeyboardControls = new HashSet<string> { "1", "2", "3", "4", "5", "6", "tab", "delete" };

    // What the cursor is on.
    private enum CursorPlace
    {
        Field, // Nothing but the battlefield, or a canvas to draw on.
        ModUI,
        OtherUI, // The game's, or the configuration window.
    }

    private const float ScreenCoverRatio = 0.9f; // Of the screen on both axes. A larger object is a cover, not an element of the game's UI.

    private readonly Transform uiRoot;
    private readonly Image blocker; // Transparent, behind the rest of the mod's UI: clicks stop here instead of at the game's UI.

    private readonly ActionBlocker keyBlocker = new ActionBlocker(
        control => control.device.TryCast<Keyboard>() != null && KeyboardControls.Contains(control.name), true);
    private readonly ActionBlocker penBlocker = new ActionBlocker(
        control => control.device.TryCast<Mouse>() != null && control.name == "leftButton", true);
    private readonly ActionBlocker eraserBlocker = new ActionBlocker(
        control => control.device.TryCast<Mouse>() != null && control.name == "rightButton", false);

    private readonly HashSet<string> loggedElements = new HashSet<string>();

    private bool closed;
    private CursorPlace place; // Kept while the left button is held: a press belongs to where it began.

    /// <summary>
    /// The opaque canvas: drawn on even where it covers the game's UI.
    /// </summary>
    public Transform DrawSurface { get; set; }

    /// <summary>
    /// Returns whether the pen may draw: not on a UI.
    /// </summary>
    public bool AllowsDrawing => closed && place == CursorPlace.Field;

    /// <summary>
    /// Returns whether the eraser may erase: on a UI too.
    /// </summary>
    public bool AllowsErasing => closed;

    public InputGate(Transform uiRoot)
    {
        this.uiRoot = uiRoot;

        blocker = new GameObject("ClickBlocker").AddComponent<Image>();
        blocker.color = Color.clear;
        blocker.raycastTarget = false;

        var rectTransform = blocker.rectTransform;
        rectTransform.SetParent(uiRoot, false);
        rectTransform.SetAsFirstSibling();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        blocker.gameObject.SetActive(false);

        return;
    }

    /// <summary>
    /// Closes or opens the gate. Called each frame: while closed, it follows the cursor onto the game's UI and off it.
    /// </summary>
    public void Update(bool closed)
    {
        if (this.closed != closed)
        {
            this.closed = closed;
            place = CursorPlace.Field;
            blocker.gameObject.SetActive(closed);
        }

        var mouse = Mouse.current;
        if (closed && !mouse.leftButton.isPressed)
            place = FindPlace(mouse.position.ReadValue());

        // The configuration window keeps its input from the game by itself.
        // The eraser comes after the pen: an action on both buttons, given back for the pen, is still kept for the eraser.
        blocker.raycastTarget = closed && place != CursorPlace.OtherUI;
        penBlocker.SetBlocked(blocker.raycastTarget);
        eraserBlocker.SetBlocked(closed && !ConfigWindow.HasCursor);
        keyBlocker.SetBlocked(closed && !ConfigWindow.IsTyping);

        return;
    }

    /// <summary>
    /// Finds what the screen position is on.
    /// </summary>
    private CursorPlace FindPlace(Vector2 screenPos)
    {
        if (ConfigWindow.HasCursor)
            return CursorPlace.OtherUI; // The window keeps the mouse from the game by itself.

        var hits = UIPointer.Raycast(screenPos); // The topmost first.
        for (var i = 0; i < hits.Count; i++)
        {
            var transform = hits[i].gameObject.transform;
            if (transform == blocker.transform)
                continue;
            if (transform.IsChildOf(DrawSurface))
                return CursorPlace.Field;
            if (transform.IsChildOf(uiRoot))
                return CursorPlace.ModUI;
            if (!IsGameUIElement(transform))
                continue;

            LogElement(transform);

            return CursorPlace.OtherUI;
        }

        return CursorPlace.Field;
    }

    /// <summary>
    /// Logs the element of the game's UI the pen gives way to, once each.
    /// </summary>
    private void LogElement(Transform element)
    {
        var path = element.name;
        for (var parent = element.parent; parent != null; parent = parent.parent)
            path = $"{parent.name}/{path}";

        if (loggedElements.Add(path))
            Plugin.Logger.LogInfo($"The pen gives way to the game's UI: {path}");

        return;
    }

    /// <summary>
    /// Returns whether the object hit is an element of the game's UI: not an object of the world, nor an icon over one (e.g. a squad's),
    /// nor a cover of the whole screen.
    /// </summary>
    private static bool IsGameUIElement(Transform transform)
    {
        var graphic = transform.GetComponent<Graphic>();
        if (graphic == null || transform.GetComponentInParent<DynamicOverheadInfoWindowView>(true) != null)
            return false;

        var size = graphic.rectTransform.rect.size;
        var screenSize = graphic.canvas.rootCanvas.GetComponent<RectTransform>().rect.size * ScreenCoverRatio;

        return (size.x < screenSize.x) || (size.y < screenSize.y);
    }
}
