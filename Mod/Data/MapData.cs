using System.Collections.Generic;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// A map: its minimap image and its points. A position is normalized on the image: x rightward, y downward, 0 ~ 1.
/// </summary>
public class MapData
{
    public static readonly Rect FullImage = new Rect(0.0f, 0.0f, 1.0f, 1.0f);

    public Texture Texture;
    public Rect UVRect = FullImage; // The image's part of the texture.

    // The area units can go in: the perimeter less the obstacles, as polygons. No perimeter: not known.
    public List<Vector2> Perimeter = new List<Vector2>();
    public List<List<Vector2>> Obstacles = new List<List<Vector2>>();

    public List<StartPoint> StartPoints = new List<StartPoint>(); // In their order: A, B, C...
    public List<StrategicPoint> StrategicPoints = new List<StrategicPoint>();
}

/// <summary>
/// Where a player starts: the game's battle slot, or 0 if not known.
/// </summary>
public struct StartPoint
{
    public int SlotId;
    public Vector2 Position;
}

/// <summary>
/// A point to capture.
/// </summary>
public struct StrategicPoint
{
    public int EntityId; // The game's.
    public PointType Type;
    public Vector2 Position;
}

/// <summary>
/// The kinds of strategic points.
/// </summary>
public enum PointType
{
    Requisition,
    Power,
    VictoryPoint,
}
