using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Tracks which UI elements are under the cursor each frame via EventSystem raycast.
/// </summary>
[DefaultExecutionOrder(-100)]
public class UIRaycastTracker : GlobalSingletonBehaviour<UIRaycastTracker>
{
    public readonly List<RaycastResult> Results = new List<RaycastResult>();

    public int ResultCount => Results.Count;

    /// <summary>
    /// Raycasts all active canvases at the current cursor position. The OS cursor (see ApplicationSetup.GetCursorViewportPosition):
    /// while the window is click-through and unfocused it receives no mouse messages, so Unity's own mouse position stays still.
    /// </summary>
    private void Update()
    {
        Results.Clear();

        var eventSystem = EventSystem.current;
        if (eventSystem == null)
            return;

        var ped = new PointerEventData(eventSystem)
        {
            position = ApplicationSetup.GetCursorViewportPosition()
        };

        eventSystem.RaycastAll(ped, Results);
    }

    /// <summary>
    /// Returns whether any raycast hit belongs to the given transform's hierarchy.
    /// </summary>
    public bool IsHit(Transform parent)
        => Results.Any(x => x.gameObject.transform == parent || x.gameObject.transform.IsChildOf(parent));
}
