namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The position of a point, as a state recorded in the history. Editor state: never part of the map data.
/// </summary>
public readonly record struct PointPosition(float X, float Y, float U, float V);
