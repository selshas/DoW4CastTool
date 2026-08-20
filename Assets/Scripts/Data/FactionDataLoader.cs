using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Loads faction data from StreamingAssets/Factions/.
//
//   StreamingAssets/Factions/
//     {FactionName}/
//       Symbol.png (or .jpg/.jpeg)
//       Heroes/
//         {HeroName}/
//           Portrait.png (or .jpg/.jpeg)
[DefaultExecutionOrder(-300)]
public class FactionDataLoader : GlobalSingletonBehaviour<FactionDataLoader>
{
    public Texture2D FactionSymbolPlaceholderTexture { get; private set; }
    public Texture2D HeroPortraitPlaceholderTexture { get; private set; }

    public bool IsLoaded { get; private set; } = false;
    public Dictionary<string, FactionData> Factions { get; private set; } = new Dictionary<string, FactionData>();

    /// <summary>
    /// Loads all faction data from StreamingAssets on initialization.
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
            throw new NullReferenceException($"[{nameof(FactionDataLoader)}] Faction does not have hero '{heroName}'.");

        return heroData;
    }

    /// <summary> Loads all faction data from StreamingAssets/Factions/. </summary>
    private void Load()
    {
        Factions.Clear();

        var root = Path.Combine(Application.streamingAssetsPath, "Factions");
        if (!Directory.Exists(root))
            return;

        var factionDirs = Directory.GetDirectories(root);
        Array.Sort(factionDirs);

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
            return heroes;

        var heroDirs = Directory.GetDirectories(heroesDir);
        Array.Sort(heroDirs);

        foreach (var heroDir in heroDirs)
        {
            var heroName = Path.GetFileName(heroDir);
            var portrait = LoadFactionSymbol(heroDir, "Portrait", $"{factionName}_{heroName}");
            if (portrait == null)
                continue;

            heroes.Add(heroName, new HeroData
            {
                Name = heroName,
                FactionName = factionName,
                PortraitTexture = portrait,
            });
        }

        return heroes;
    }

    /// <summary> Loads an image file as a Sprite from the given directory and base name. </summary>
    private static Texture2D LoadFactionSymbol(string dirPath, string filename, string textureName)
    {
        var imagePath = FindImageFile(dirPath, filename);
        if (imagePath == null)
            return null;

        var bytes = File.ReadAllBytes(imagePath);
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(bytes))
            return null;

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

    public FactionData GetRandomFaction()
    {
        var factionName = GetRandomFactionName();

        return Factions[factionName];
    }

    public string GetRandomFactionName()
    {
        var factionNames = Factions.Keys.ToArray();
        var factionCount = Factions.Count;

        return factionNames[Random.Range(0, factionCount)];
    }

    public string[] GetHeroNames(string factionName)
    {
        if (!Factions.TryGetValue(factionName, out var faction))
            throw new Exception($"FactionName '{factionName}' does not exist");

        return faction.Heroes.Keys.OrderBy(x => x).ToArray();
    }

    public string GetRandomHeroName(string factionName)
    {
        if (!Factions.TryGetValue(factionName, out var faction))
            throw new Exception($"FactionName '{factionName}' does not exist");

        var heroNames = faction.Heroes.Keys.ToArray();
        var heroCount = faction.Heroes.Count;

        return heroNames[Random.Range(0, heroCount)];
    }

}