using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Creates and places what is shown on the minimap. Sizes are in the minimap's pixels, as if it were of 1024.
/// </summary>
public static class MinimapMarkers
{
    private const float ReferenceSize = 1024.0f;

    /// <summary>
    /// Creates an image which lets the clicks through.
    /// </summary>
    public static Image Create(Transform parent, Sprite sprite, float size)
    {
        var image = new GameObject("Marker").AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = new Vector2(size, size);

        return image;
    }

    /// <summary>
    /// Places the marker centred at the position (see MapData) on the minimap.
    /// </summary>
    public static void Place(RectTransform marker, Vector2 position, RectTransform minimap)
    {
        marker.anchorMin = new Vector2(position.x, 1.0f - position.y); // The position's y goes down the minimap; anchors go up.
        marker.anchorMax = marker.anchorMin;
        marker.anchoredPosition = Vector2.zero;
        marker.localScale = Vector3.one * (minimap.rect.width / ReferenceSize);

        return;
    }

    /// <summary>
    /// Returns the colour of the battle slot's player. Null for nobody's.
    /// </summary>
    public static Color? GetPlayerColor(int slotId)
        => MatchDataManager.MatchData?.FindPlayer(slotId)?.Color;
}
