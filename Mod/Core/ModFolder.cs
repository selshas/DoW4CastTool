using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's folder in the game: BepInEx/plugins/DoW4CastTool. publish.bat copies the repository's Content and Shared there.
/// </summary>
public static class ModFolder
{
    private static readonly string Root = Path.Combine(Paths.PluginPath, "DoW4CastTool");

    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    /// <summary>
    /// Returns the full path of a file or folder of the mod.
    /// </summary>
    public static string GetPath(string relativePath) => Path.Combine(Root, relativePath);

    /// <summary>
    /// Loads an image file of the mod, once. Null when it is not there.
    /// </summary>
    public static Texture2D LoadTexture(string relativePath)
    {
        if (textures.TryGetValue(relativePath, out var loadedTexture))
            return loadedTexture;

        var path = GetPath(relativePath);
        if (!File.Exists(path))
            return null;

        var texture = new Texture2D(2, 2)
        {
            hideFlags = HideFlags.HideAndDontSave, // Kept when the game unloads its unused assets between scenes.
            wrapMode = TextureWrapMode.Clamp,
        };
        ImageConversion.LoadImage(texture, File.ReadAllBytes(path));
        textures.Add(relativePath, texture);

        return texture;
    }
}
