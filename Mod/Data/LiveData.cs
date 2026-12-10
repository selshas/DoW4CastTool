using System.Collections.Generic;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// What changes on the map during the match, as it is now.
/// </summary>
public class LiveState
{
    public List<MapEntity> Entities = new List<MapEntity>();
    public PointState[] Points; // In the order of the map's strategic points.
}

/// <summary>
/// A player's unit or building as it is now. The position is the map's (see MapData).
/// </summary>
public struct MapEntity
{
    public MapEntityType Type;
    public int SlotId; // The player's battle slot.
    public Vector2 Position;
    public bool UnderConstruction;
}

/// <summary>
/// The kinds of entities. A later one is shown over an earlier one.
/// </summary>
public enum MapEntityType
{
    Building,
    Unit,
    Hero,
}

/// <summary>
/// A strategic point as it is now. The slots are battle slots, 0 for none.
/// </summary>
public struct PointState
{
    public int OwnerSlotId;

    public bool BeingCaptured; // Neutralized, if it has an owner.
    public int CapturerSlotId;
    public float Progress; // 0 ~ 1: up while being captured, down while being neutralized.

    public int Tier; // Of the listening post on it, 1 ~ 3. 0 without a finished one.
}
