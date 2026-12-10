using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's settings: BepInEx/config/dow4casttool.mod.cfg.
/// </summary>
public static class ModConfig
{
    public static Hotkey ToggleKey { get; private set; }

    public static Hotkey ScreenCanvasKey { get; private set; }
    public static Hotkey MinimapCanvasKey { get; private set; }
    public static Hotkey MatchPanelKey { get; private set; }

    /// <summary>
    /// Reads the settings. The missing ones are added to the file with their defaults.
    /// </summary>
    public static void Load(ConfigFile config)
    {
        ToggleKey = new Hotkey(config.Bind("General", "ToggleKey", Key.F11, "Turns the mod on and off."));

        ScreenCanvasKey = new Hotkey(config.Bind("Apps", "ScreenCanvasKey", Key.F1, "Shows or hides the screen canvas."));
        MinimapCanvasKey = new Hotkey(config.Bind("Apps", "MinimapCanvasKey", Key.F2, "Shows or hides the minimap canvas."));
        MatchPanelKey = new Hotkey(config.Bind("Apps", "MatchPanelKey", Key.F3, "Shows or hides the match panel."));

        return;
    }
}
