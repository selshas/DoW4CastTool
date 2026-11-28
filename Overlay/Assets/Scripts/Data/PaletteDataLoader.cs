using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// A colour of the player palette: its key (what MatchPlayer.Color stores), its name in the game, and its value.
/// </summary>
public readonly struct PaletteColor
{
    public readonly string Key;
    public readonly string Label;
    public readonly Color32 Color;

    /// <summary>
    /// Creates a palette colour.
    /// </summary>
    public PaletteColor(string key, string label, Color32 color)
    {
        Key = key;
        Label = label;
        Color = color;
    }
}

/// <summary>
/// The game's player colours (its in-game colour settings), in the game's order, from {Shared}/PlayerPalette.json, which the web app reads too.
/// Read on first use (on the main thread, see ExternalFolder). A missing or invalid file throws: the shared data is broken.
/// </summary>
public static class PaletteDataLoader
{
    private const string FileName = "PlayerPalette.json";

    // The file's layout, for JsonUtility: { "colors": [ { "key", "label", "hex" }, ... ] }. The field names are the file's.
    [Serializable]
    private class PaletteFile
    {
        public List<ColorEntry> colors;
    }

    [Serializable]
    private class ColorEntry
    {
        public string key;
        public string label;
        public string hex;
    }

    private static List<PaletteColor> colors;
    private static Dictionary<string, PaletteColor> colorsByKey;

    public static IReadOnlyList<PaletteColor> Colors
    {
        get
        {
            if (colors == null)
                Load();

            return colors;
        }
    }

    /// <summary>
    /// Returns the colour of the key (e.g. a MatchPlayer.Color). An unknown key throws: the match data does not match the palette.
    /// </summary>
    public static PaletteColor GetColor(string key)
    {
        if (colors == null)
            Load();

        if ((key == null) || (!colorsByKey.TryGetValue(key, out var color)))
            throw new KeyNotFoundException($"[{nameof(PaletteDataLoader)}] Player colour '{key}' is not in the palette.");

        return color;
    }

    /// <summary>
    /// Reads the colours from the shared file, and indexes them by their key.
    /// </summary>
    private static void Load()
    {
        var path = Path.Combine(ExternalFolder.Shared, FileName);
        if (!File.Exists(path))
            throw new FileNotFoundException($"[{nameof(PaletteDataLoader)}] Player palette not found: '{path}'.");

        var file = JsonUtility.FromJson<PaletteFile>(File.ReadAllText(path));
        if ((file == null) || (file.colors == null))
            throw new InvalidDataException($"[{nameof(PaletteDataLoader)}] No \"colors\" in '{path}'.");

        var loadedColors = new List<PaletteColor>();
        var loadedColorsByKey = new Dictionary<string, PaletteColor>();
        foreach (var entry in file.colors)
        {
            if (!ColorUtility.TryParseHtmlString(entry.hex, out var value))
                throw new InvalidDataException($"[{nameof(PaletteDataLoader)}] Colour '{entry.key}' has an invalid hex '{entry.hex}' in '{path}'.");

            var color = new PaletteColor(entry.key, entry.label, value);
            loadedColors.Add(color);
            loadedColorsByKey.Add(color.Key, color);
        }

        colorsByKey = loadedColorsByKey;
        colors = loadedColors;

        return;
    }
}
