using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// Makes a texture of where units can go on a map. A pixel holds its distance to the area's edge, 16 steps per pixel: above 128 inside,
/// below outside. The minimap's shader draws the border and the outside by it. Positions are in UV.
/// </summary>
public static class PlayableAreaTexture
{
    private const int Size = 1024;

    private const float Passage = 2.0f; // Half the width in pixels of the narrowest gap a unit passes: the map's outline has seams.
    private const int SeedSearchRange = 40; // A start point may be on something; the ground is near.

    private const float DistanceStep = 16.0f;
    private const float Diagonal = 1.4142f;

    /// <summary>
    /// Makes the texture: the map's perimeter less the obstacles, as far as it is reached from the seeds.
    /// </summary>
    public static Texture2D Create(Vector2[] perimeter, List<Vector2[]> obstacles, List<Vector2> seeds)
    {
        var area = new bool[Size * Size];
        Fill(area, perimeter, true);
        foreach (var obstacle in obstacles)
            Fill(area, obstacle, false);

        KeepReachable(area, seeds);

        var texture = new Texture2D(Size, Size, TextureFormat.R8, false, true)
        {
            hideFlags = HideFlags.HideAndDontSave, // Kept when the game unloads its unused assets between scenes.
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.LoadRawTextureData(ToPixels(area));
        texture.Apply();

        return texture;
    }

    /// <summary>
    /// Sets the pixels inside the polygon, row by row: between each pair of its edges crossing the row.
    /// </summary>
    private static void Fill(bool[] area, Vector2[] polygon, bool value)
    {
        var crossings = new List<float>();
        for (var y = 0; y < Size; y++)
        {
            var rowY = (y + 0.5f) / Size;
            crossings.Clear();
            for (var i = 0; i < polygon.Length; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Length];
                if ((a.y > rowY) != (b.y > rowY))
                    crossings.Add(a.x + ((b.x - a.x) * (rowY - a.y) / (b.y - a.y)));
            }

            crossings.Sort();
            for (var i = 0; i + 1 < crossings.Count; i += 2)
            {
                var start = Math.Max(0, (int)Math.Ceiling((crossings[i] * Size) - 0.5f));
                var end = Math.Min(Size - 1, (int)Math.Floor((crossings[i + 1] * Size) - 0.5f));
                for (var x = start; x <= end; x++)
                    area[(y * Size) + x] = value;
            }
        }

        return;
    }

    /// <summary>
    /// Removes the parts of the area no unit reaches from the seeds. Nothing when no seed is in the area.
    /// </summary>
    private static void KeepReachable(bool[] area, List<Vector2> seeds)
    {
        var distances = GetDistances(area, false);
        var reached = new bool[Size * Size];
        var pending = new Stack<int>();

        // Reaches a pixel once, when it is far enough from the edge to pass.
        void Reach(int index)
        {
            if (reached[index] || distances[index] <= Passage)
                return;

            reached[index] = true;
            pending.Push(index);
        }

        foreach (var seed in seeds)
            Reach(FindOpenPixel(distances, seed));

        if (pending.Count == 0)
            return;

        while (pending.Count > 0)
        {
            var index = pending.Pop();
            var x = index % Size;
            if (x > 0)
                Reach(index - 1);
            if (x < Size - 1)
                Reach(index + 1);
            if (index >= Size)
                Reach(index - Size);
            if (index < Size * (Size - 1))
                Reach(index + Size);
        }

        // The reached pixels are the area's inner ones: back to its edge.
        var distancesToReached = GetDistances(reached, true);
        for (var i = 0; i < area.Length; i++)
            area[i] &= (distancesToReached[i] <= Passage + 1.0f);

        return;
    }

    /// <summary>
    /// Returns the pixel nearest to the position which is open enough to pass, or the position's own when none is near.
    /// </summary>
    private static int FindOpenPixel(float[] distances, Vector2 position)
    {
        var centerX = Math.Clamp((int)(position.x * Size), 0, Size - 1);
        var centerY = Math.Clamp((int)(position.y * Size), 0, Size - 1);
        var nearest = (centerY * Size) + centerX;
        var nearestSqrDistance = int.MaxValue;
        for (var y = Math.Max(0, centerY - SeedSearchRange); y <= Math.Min(Size - 1, centerY + SeedSearchRange); y++)
        {
            for (var x = Math.Max(0, centerX - SeedSearchRange); x <= Math.Min(Size - 1, centerX + SeedSearchRange); x++)
            {
                var sqrDistance = ((x - centerX) * (x - centerX)) + ((y - centerY) * (y - centerY));
                if ((distances[(y * Size) + x] <= Passage) || (sqrDistance >= nearestSqrDistance))
                    continue;

                nearest = (y * Size) + x;
                nearestSqrDistance = sqrDistance;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Converts the area to the texture's pixels (see the class).
    /// </summary>
    private static byte[] ToPixels(bool[] area)
    {
        var distancesToInside = GetDistances(area, true);
        var distancesToOutside = GetDistances(area, false);
        var pixels = new byte[area.Length];
        for (var i = 0; i < pixels.Length; i++)
        {
            var distance = (area[i])
                ? distancesToOutside[i] - 0.5f
                : 0.5f - distancesToInside[i];
            pixels[i] = (byte)Math.Clamp(128.0f + (distance * DistanceStep), 0.0f, 255.0f);
        }

        return pixels;
    }

    /// <summary>
    /// Returns each pixel's distance to the nearest one of the value, summing steps between neighbours: down the rows, then back up.
    /// </summary>
    private static float[] GetDistances(bool[] area, bool value)
    {
        var distances = new float[area.Length];
        for (var i = 0; i < distances.Length; i++)
        {
            distances[i] = (area[i] == value)
                ? 0.0f
                : float.MaxValue;
        }

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
                ShortenBy(distances, x, y, -1);
        }

        for (var y = Size - 1; y >= 0; y--)
        {
            for (var x = Size - 1; x >= 0; x--)
                ShortenBy(distances, x, y, 1);
        }

        return distances;
    }

    /// <summary>
    /// Shortens the pixel's distance by way of its neighbours on one side: of its row and the next one, in the direction (-1 or 1).
    /// </summary>
    private static void ShortenBy(float[] distances, int x, int y, int direction)
    {
        var index = (y * Size) + x;
        var shortest = distances[index];
        var rowIndex = index + (direction * Size);
        var hasRow = ((y + direction >= 0) && (y + direction < Size));

        if ((x + direction >= 0) && (x + direction < Size))
            shortest = Math.Min(shortest, distances[index + direction] + 1.0f);
        if (hasRow)
            shortest = Math.Min(shortest, distances[rowIndex] + 1.0f);
        if (hasRow && (x > 0))
            shortest = Math.Min(shortest, distances[rowIndex - 1] + Diagonal);
        if (hasRow && (x < Size - 1))
            shortest = Math.Min(shortest, distances[rowIndex + 1] + Diagonal);

        distances[index] = shortest;

        return;
    }
}
