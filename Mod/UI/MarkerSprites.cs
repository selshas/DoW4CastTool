using System;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The simple shapes of the minimap's markers: white to be coloured, with a black outline.
/// </summary>
public static class MarkerSprites
{
    private const int Size = 128;
    private const float Outline = 0.22f; // As the rest of the numbers here, of half the size.
    private const float StarOutline = 0.12f;
    private const float StarInnerRadius = 0.5f;
    private const float StarHalfPoint = MathF.PI / 5.0f; // The angle from a point's tip to the notch beside it.

    public static readonly Sprite Disc = Create((x, y) => GetColor(1.0f - Length(x, y), Outline));
    public static readonly Sprite Square = Create((x, y) => GetColor(1.0f - Math.Max(Math.Abs(x), Math.Abs(y)), Outline));
    public static readonly Sprite Star = Create((x, y) => GetColor(GetStarDepth(x, y), StarOutline));
    public static readonly Sprite Ring = Create((x, y) => GetColor(GetRingDepth(x, y, 0.465f), 0.102f));
    public static readonly Sprite ThinRing = Create((x, y) => GetColor(GetRingDepth(x, y, 0.371f), 0.062f)); // To be shown larger.

    // The Roman numerals from I: upright bars joined by a serif at the top and the bottom.
    private const float NumeralOutline = 0.24f;
    private const float NumeralHalfHeight = 0.98f;
    private const float NumeralSpacing = 0.39f; // Between the bars.
    private const float BarHalfWidth = 0.36f;
    private const float SerifHalfHeight = 0.35f;
    private const float SerifOverhang = 0.5f; // From the outermost bar's middle.

    private static readonly Sprite[] numerals = { CreateNumeral(1), CreateNumeral(2), CreateNumeral(3) };

    /// <summary>
    /// Returns the Roman numeral of the number: up to III.
    /// </summary>
    public static Sprite GetNumeral(int number) => numerals[Math.Min(number, numerals.Length) - 1];

    /// <summary>
    /// Creates the Roman numeral of as many bars.
    /// </summary>
    private static Sprite CreateNumeral(int barCount)
        => Create((x, y) => GetColor(GetNumeralDepth(x, y, barCount), NumeralOutline));

    /// <summary>
    /// Creates a sprite by the colour of each position: -1 ~ 1 on both axes.
    /// </summary>
    private static Sprite Create(Func<float, float, Color32> getColor)
    {
        var pixels = new Color32[Size * Size];
        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = getColor(ToPosition(i % Size), ToPosition(i / Size));

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
        {
            hideFlags = HideFlags.HideAndDontSave, // Kept when the game unloads its unused assets between scenes.
            wrapMode = TextureWrapMode.Clamp,
        };
        texture.SetPixels32(pixels);
        texture.Apply();

        var rect = new Rect(0.0f, 0.0f, Size, Size);
        var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100.0f, 0, SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;

        return sprite;
    }

    /// <summary>
    /// Returns the colour at the distance inside a shape's edge: the outline, then the fill.
    /// </summary>
    private static Color32 GetColor(float depth, float outline)
    {
        var fill = (byte)(255.0f * Smooth(depth - outline));

        return new Color32(fill, fill, fill, (byte)(255.0f * Smooth(depth)));
    }

    /// <summary>
    /// Returns the distance inside the nearest edge of a ring.
    /// </summary>
    private static float GetRingDepth(float x, float y, float thickness)
    {
        var outerDepth = 1.0f - Length(x, y);

        return Math.Min(outerDepth, thickness - outerDepth);
    }

    /// <summary>
    /// Returns the distance inside the edge of a Roman numeral of as many bars.
    /// </summary>
    private static float GetNumeralDepth(float x, float y, int barCount)
    {
        var outermostBar = (barCount - 1) * NumeralSpacing * 0.5f;
        var depth = GetBoxDepth(x, MathF.Abs(y) - (NumeralHalfHeight - SerifHalfHeight), outermostBar + SerifOverhang, SerifHalfHeight);
        for (var i = 0; i < barCount; i++)
            depth = Math.Max(depth, GetBoxDepth(x + outermostBar - (i * NumeralSpacing), y, BarHalfWidth, NumeralHalfHeight));

        return depth;
    }

    /// <summary>
    /// Returns the distance inside the nearest edge of a box centred at the origin.
    /// </summary>
    private static float GetBoxDepth(float x, float y, float halfWidth, float halfHeight)
        => Math.Min(halfWidth - MathF.Abs(x), halfHeight - MathF.Abs(y));

    /// <summary>
    /// Returns the distance inside the edge of a five-pointed star, pointing up.
    /// </summary>
    private static float GetStarDepth(float x, float y)
    {
        // Every half of a point is the same: the position is taken to the one whose tip is at (1, 0).
        var angle = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(x, y), StarHalfPoint * 2.0f));
        var radius = Length(x, y);

        // Its edge is the line from the tip to the notch.
        var edgeX = (StarInnerRadius * MathF.Cos(StarHalfPoint)) - 1.0f;
        var edgeY = StarInnerRadius * MathF.Sin(StarHalfPoint);
        var fromTipX = (radius * MathF.Cos(angle)) - 1.0f;
        var fromTipY = radius * MathF.Sin(angle);

        return ((edgeY * -fromTipX) + (edgeX * fromTipY)) / Length(edgeX, edgeY);
    }

    /// <summary>
    /// Returns 1 inside an edge, 0 outside, smoothed over a pixel inside it.
    /// </summary>
    private static float Smooth(float depth) => Math.Clamp(depth * Size * 0.5f, 0.0f, 1.0f);

    /// <summary>
    /// Returns the position of a pixel's centre.
    /// </summary>
    private static float ToPosition(int pixel) => ((pixel + 0.5f) / Size * 2.0f) - 1.0f;

    /// <summary>
    /// Returns the distance from the centre.
    /// </summary>
    private static float Length(float x, float y) => MathF.Sqrt((x * x) + (y * y));
}
