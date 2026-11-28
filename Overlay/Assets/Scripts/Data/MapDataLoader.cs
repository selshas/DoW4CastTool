using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Loads map data from {Content}/Maps/. The content folder is shared with the web app (see ExternalFolder).
// Each map is a subfolder. Its folder name (arbitrary, e.g. `Cinder's Pit` or `0. Cinder's Pit`) identifies the map:
//
//   {Shared}/Images/NotFound.png — fallback image when a map is missing
//   {Content}/Maps/
//     {Map Name}/
//       minimap.png              — minimap image (png or jpg)
//       mapData.json              — display names, game mode and player count (used by the web app)

[DefaultExecutionOrder(-300)]
public class MapDataLoader : GlobalSingletonBehaviour<MapDataLoader>
{
    public static Dictionary<string, MapData> Maps { get; private set; } = new Dictionary<string, MapData>();
    public static Texture2D NotFoundTexture { get; private set; }

    protected override void OnInitialize()
    {
        LoadAll();

        return;
    }

    public void LoadAll()
    {
        Maps.Clear();
        NotFoundTexture = LoadNotFoundTexture();

        var root = Path.Combine(ExternalFolder.Content, "Maps");
        if (!Directory.Exists(root))
        {
            Debug.LogError($"[{nameof(MapDataLoader)}] Maps folder not found: '{root}'.");
            return;
        }

        var mapDirs = Directory.GetDirectories(root);
        System.Array.Sort(mapDirs, NaturalStringComparer.Instance);

        foreach (var dir in mapDirs)
        {
            var mapData = LoadMap(dir);
            if (mapData != null)
                Maps.Add(mapData.Name, mapData);
        }

        Debug.Log($"[{nameof(MapDataLoader)}] {Maps.Count} maps has been loaded.");

        return;
    }

    private MapData LoadMap(string dirPath)
    {
        var mapName = Path.GetFileName(dirPath);

        var texturePath = FindImageFile(dirPath);
        if (texturePath == null)
        {
            Debug.LogError($"[{nameof(MapDataLoader)}] Map '{mapName}' skipped: no minimap.png or minimap.jpg in '{dirPath}'.");
            return null;
        }

        var bytes = File.ReadAllBytes(texturePath);
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(bytes))
        {
            Debug.LogError($"[{nameof(MapDataLoader)}] Map '{mapName}' skipped: not a readable image: '{texturePath}'.");
            return null;
        }

        tex.name = mapName;

        return new MapData
        {
            Name = mapName,
            MinimapTexture = tex,
        };
    }

    /// <summary>
    /// Loads the NotFound.png fallback texture from the shared images.
    /// </summary>
    private Texture2D LoadNotFoundTexture()
    {
        var path = Path.Combine(ExternalFolder.Shared, "Images", "NotFound.png");
        if (!File.Exists(path))
        {
            Debug.LogError($"[{nameof(MapDataLoader)}] Fallback image not found: '{path}'.");
            return null;
        }

        var bytes = File.ReadAllBytes(path);
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(bytes))
        {
            Debug.LogError($"[{nameof(MapDataLoader)}] Not a readable image: '{path}'.");
            return null;
        }

        tex.name = "NotFound";

        return tex;
    }

    private string FindImageFile(string dirPath)
    {
        var extensions = new[] { "minimap.png", "minimap.jpg" };
        foreach (var name in extensions)
        {
            var path = Path.Combine(dirPath, name);
            if (File.Exists(path))
                return path;
        }

        return null;
    }

}