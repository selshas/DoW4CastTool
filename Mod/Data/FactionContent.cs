using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The factions' images: Content/Factions. A faction's folder is named as the game's faction (e.g. SpaceMarine).
/// </summary>
public static class FactionContent
{
    /// <summary>
    /// Returns the faction's symbol, or null.
    /// </summary>
    public static Texture2D GetSymbol(string factionName) => ModFolder.LoadTexture($"Content/Factions/{factionName}/Symbol.png");
}
