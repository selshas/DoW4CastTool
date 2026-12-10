using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DoW4CastTool.Mod;

/// <summary>
/// What of the UI is at a screen position. Asked, not notified: the elements are not MonoBehaviours, so they get no pointer event.
/// </summary>
public static class UIPointer
{
    /// <summary>
    /// Returns the topmost UI object at the screen position, or null.
    /// </summary>
    public static Transform GetObject(Vector2 screenPos)
    {
        var hits = Raycast(screenPos);

        return (hits.Count > 0) ? hits[0].gameObject.transform : null;
    }

    /// <summary>
    /// Returns what is at the screen position, the topmost first: the mod's UI and the game's, and the world's objects taking clicks.
    /// </summary>
    public static Il2CppSystem.Collections.Generic.List<RaycastResult> Raycast(Vector2 screenPos)
    {
        var hits = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
        var eventSystem = EventSystem.current;
        if (eventSystem == null)
            return hits;

        var pointer = new PointerEventData(eventSystem)
        {
            position = screenPos,
        };
        eventSystem.RaycastAll(pointer, hits);

        return hits;
    }

    /// <summary>
    /// Returns which of the elements is at the screen position: on the topmost object there, or on its nearest parent. Null for none.
    /// </summary>
    public static T GetElement<T>(Vector2 screenPos, List<T> elements) where T : UIElement
    {
        for (var current = GetObject(screenPos); current != null; current = current.parent)
        {
            var element = elements.Find(candidate => candidate.Transform == current);
            if (element != null)
                return element;
        }

        return null;
    }
}
