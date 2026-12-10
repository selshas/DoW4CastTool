using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's assets, from the bundle beside the plugin (built by the Overlay project's Tools > Export Mod Bundle).
/// </summary>
public static class ModAssets
{
    private static readonly string BundlePath = Path.Combine(Paths.PluginPath, "DoW4CastTool", "dow4casttool.bundle");

    private static AssetBundle bundle;

    /// <summary>
    /// Loads an asset of the bundle by its path in the Overlay project (Assets/...).
    /// </summary>
    public static T Load<T>(string path) where T : Object
        => (T)Load(path, typeof(T));

    /// <summary>
    /// Loads an asset of the bundle by its path in the Overlay project (Assets/...), as the type.
    /// The asset is kept when the game unloads its unused assets between scenes. A missing bundle or asset throws.
    /// </summary>
    public static object Load(string path, Type type)
    {
        if (bundle == null)
            bundle = LoadBundle();

        var asset = bundle.LoadAsset(path, Il2CppType.From(type));
        if (asset == null)
            throw new FileNotFoundException($"No {type.Name} '{path}' in '{BundlePath}'.");

        asset.hideFlags = HideFlags.DontUnloadUnusedAsset;

        return Activator.CreateInstance(type, asset.Pointer); // The asset, seen as the type (LoadAsset returns a plain Object).
    }

    /// <summary>
    /// Loads the sprites of a sprite sheet of the bundle.
    /// </summary>
    public static List<Sprite> LoadSprites(string path)
    {
        if (bundle == null)
            bundle = LoadBundle();

        var sprites = new List<Sprite>();
        var request = bundle.LoadAssetWithSubAssetsAsync(path, Il2CppType.Of<Sprite>()); // The game has no synchronous one: the next line waits for it.
        foreach (var asset in request.allAssets)
        {
            asset.hideFlags = HideFlags.DontUnloadUnusedAsset;
            sprites.Add(asset.Cast<Sprite>());
        }

        return sprites;
    }

    /// <summary>
    /// Loads the bundle file. Unity refuses a file built by an incompatible version.
    /// </summary>
    private static AssetBundle LoadBundle()
    {
        if (!File.Exists(BundlePath))
            throw new FileNotFoundException($"Bundle not found: '{BundlePath}'.");

        var loadedBundle = AssetBundle.LoadFromFileAsync(BundlePath).assetBundle; // Reading it at once completes the load.
        if (loadedBundle == null)
            throw new IOException($"The game cannot load the bundle: '{BundlePath}'.");

        return loadedBundle;
    }
}
