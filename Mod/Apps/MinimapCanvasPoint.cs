using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// A strategic point on the minimap, with a ring of its owner's colour; nobody's one has the capturing player's, filling up by the progress.
/// A victory point is white, so it takes the owner's colour itself instead of the ring.
/// A listening post's tier is shown below it, of the owner's colour: I, II, III.
/// </summary>
public class MinimapCanvasPoint
{
    // The rings' diameters. The markers' images have a margin.
    private const float RingSize = 60.0f;
    private const float VictoryPointRingSize = 99.5f;

    private const float TierSize = 28.0f;
    private const float TierOffset = -31.0f; // From the marker's centre: on the ring's bottom.

    private readonly bool isVictoryPoint;
    private readonly Image icon;
    private readonly Image ring;
    private readonly Image tier;

    public MinimapCanvasPoint(GameObject marker, StrategicPoint point)
    {
        isVictoryPoint = (point.Type == PointType.VictoryPoint);
        icon = marker.GetComponent<Image>();

        ring = (isVictoryPoint)
            ? MinimapMarkers.Create(icon.transform, MarkerSprites.ThinRing, VictoryPointRingSize)
            : MinimapMarkers.Create(icon.transform, MarkerSprites.Ring, RingSize);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Bottom; // As the game's: clockwise from the bottom.

        tier = MinimapMarkers.Create(icon.transform, null, TierSize);
        tier.rectTransform.anchoredPosition = new Vector2(0.0f, TierOffset);

        Show(new PointState());

        return;
    }

    /// <summary>
    /// Shows the point's state. While it is neutralized, its owner's colour goes down.
    /// </summary>
    public void Show(PointState state)
    {
        var ownerColor = MinimapMarkers.GetPlayerColor(state.OwnerSlotId);
        var ringColor = ownerColor ?? MinimapMarkers.GetPlayerColor(state.CapturerSlotId);

        if (isVictoryPoint)
            icon.color = ownerColor ?? Color.white;

        ring.enabled = (ringColor != null) && (state.BeingCaptured || !isVictoryPoint);
        ring.color = ringColor ?? Color.clear;
        ring.fillAmount = (state.BeingCaptured)
            ? state.Progress
            : 1.0f;

        tier.enabled = (state.Tier > 0);
        tier.color = ownerColor ?? Color.white;
        tier.sprite = (tier.enabled)
            ? MarkerSprites.GetNumeral(state.Tier)
            : null;

        return;
    }
}
