using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Loads faction data from {Content}/Factions/. The content folder is shared with the web app (see ExternalFolder).
//
//   {Content}/Factions/
//     {FactionName}/
//       Symbol.png (or .jpg/.jpeg)
//       factionData.json          — display names per language (used by the web app)
//       Heroes/
//         {HeroName}/
//           Portrait.png (or .jpg/.jpeg)
//           heroData.json
// Folder names are arbitrary (e.g. `Ork` or `0. Captain`) and identify the faction or hero.
[DefaultExecutionOrder(-300)]
public class FactionDataLoader : GlobalSingletonBehaviour<FactionDataLoader>
{
    public bool IsLoaded { get; private set; } = false;
    public Dictionary<string, FactionData> Factions { get; private set; } = new Dictionary<string, FactionData>();

    /// <summary>
    /// Loads all faction data from the content folder on initialization.
    /// </summary>
    protected override void OnInitialize()
    {
        Load();

        IsLoaded = true;

        return;
    }

    /// <summary> Returns the FactionData for the given name. </summary>
    public FactionData GetFactionByName(string factionName)
    {
        if (factionName == null)
            throw new NullReferenceException($"[{nameof(FactionDataLoader)}] Faction name must not be null.");

        if (!Factions.TryGetValue(factionName, out var factionData))
            throw new NullReferenceException($"[{nameof(FactionDataLoader)}] Faction '{factionName}' does not exist.");

        return factionData;
    }

    /// <summary> Returns the HeroData for the given name. </summary>
    public HeroData GetHeroByName(string factionName, string heroName)
    {
        var factionData = GetFactionByName(factionName);
        if (!factionData.Heroes.TryGetValue(heroName, out var heroData))
            throw new NullReferenceException($"[{nameof(FactionDataLoader)}] Faction '{factionName}' does not have hero '{heroName}'.");

        return heroData;
    }

    /// <summary> Loads all faction data from {Content}/Factions/. </summary>
    private void Load()
    {
        Factions.Clear();

        var root = Path.Combine(ExternalFolder.Content, "Factions");
        if (!Directory.Exists(root))
        {
            Debug.LogError($"[{nameof(FactionDataLoader)}] Factions folder not found: '{root}'.");
            return;
        }

        var factionDirs = Directory.GetDirectories(root);
        Array.Sort(factionDirs, NaturalStringComparer.Instance);

        foreach (var dir in factionDirs)
        {
            var factionName = Path.GetFileName(dir);
            var factionData = LoadFaction(dir, factionName);
            Factions[factionName] = factionData;
        }

        return;
    }

    /// <summary> Loads a single faction's emblem and hero list from its directory. </summary>
    private static FactionData LoadFaction(string factionDirPath, string factionName)
    {
        var texture = LoadFactionSymbol(factionDirPath, "Symbol", factionName);
        var heroes = LoadHeroDatas(factionDirPath, factionName);

        var factionData = new FactionData
        {
            Name = factionName,
            SymbolTexture = texture,
            Heroes = heroes,
        };

        return factionData;
    }

    /// <summary> Loads all hero data from a faction's Heroes subdirectory. </summary>
    private static Dictionary<string, HeroData> LoadHeroDatas(string factionDirPath, string factionName)
    {
        var heroes = new Dictionary<string, HeroData>();

        var heroesDir = Path.Combine(factionDirPath, "Heroes");
        if (!Directory.Exists(heroesDir))
        {
            Debug.LogError($"[{nameof(FactionDataLoader)}] Faction '{factionName}' has no Heroes folder: '{heroesDir}'.");
            return heroes;
        }

        var heroDirs = Directory.GetDirectories(heroesDir);
        Array.Sort(heroDirs, NaturalStringComparer.Instance);

        foreach (var heroDir in heroDirs)
        {
            var heroName = Path.GetFileName(heroDir);
            var portrait = LoadFactionSymbol(heroDir, "Portrait", $"{factionName}_{heroName}");
            if (portrait == null)
                continue; // Skipped; LoadFactionSymbol reported why.

            heroes.Add(heroName, new HeroData
            {
                Name = heroName,
                FactionName = factionName,
                PortraitTexture = portrait,
            });
        }

        return heroes;
    }

    /// <summary> Loads an image file as a Sprite from the given directory and base name. Reports a missing or unreadable image. </summary>
    private static Texture2D LoadFactionSymbol(string dirPath, string filename, string textureName)
    {
        var imagePath = FindImageFile(dirPath, filename);
        if (imagePath == null)
        {
            Debug.LogError($"[{nameof(FactionDataLoader)}] No '{filename}' image (.png, .jpg, .jpeg) in '{dirPath}'.");
            return null;
        }

        var bytes = File.ReadAllBytes(imagePath);
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(bytes))
        {
            Debug.LogError($"[{nameof(FactionDataLoader)}] Not a readable image: '{imagePath}'.");
            return null;
        }

        tex.name = textureName;

        return tex;
    }

    /// <summary> Finds an image file with the given base name trying common extensions. </summary>
    private static string FindImageFile(string dirPath, string baseName)
    {
        var extensions = new[] { ".png", ".jpg", ".jpeg" };
        foreach (var ext in extensions)
        {
            var path = Path.Combine(dirPath, baseName + ext);
            if (File.Exists(path))
                return path;
        }

        return null;
    }

}