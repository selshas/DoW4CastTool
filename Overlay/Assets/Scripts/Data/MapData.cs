using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A map of the content: its minimap and its points, from its folder's minimap image and mapData.json.
/// A point's position is normalized on the minimap, as mapData.json stores it: x (u) rightward, y (v) downward, 0 ~ 1.
/// </summary>
public class MapData
{
    public string Name;
    public Texture2D MinimapTexture;
    public float Rotation; // Degrees, as mapData.json stores it (MinimapCanvas turns the minimap by it, clockwise).

    public List<Vector2> StartPoints = new List<Vector2>(); // In their order: A, B, C...
    public List<StrategicPoint> StrategicPoints = new List<StrategicPoint>();
}

/// <summary>
/// A strategic point of a map: its type ("requisition", "power" or "victoryPoint") and its normalized position (see MapData).
/// </summary>
public struct StrategicPoint
{
    // The types, as mapData.json names them.
    public const string Requisition = "requisition";
    public const string Power = "power";
    public const string VictoryPoint = "victoryPoint";

    public string Type;
    public Vector2 Position;
}
