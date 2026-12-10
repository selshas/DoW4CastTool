using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's settings: BepInEx/config/dow4casttool.mod.cfg.
/// </summary>
public static class ModConfig
{
    public static Hotkey WindowKey { get; private set; }

    public static ConfigEntry<bool> AutoTitle { get; private set; }
    public static ConfigEntry<string> CustomTitle { get; private set; }

    public static Hotkey ScreenCanvasKey { get; private set; }
    public static Hotkey MinimapCanvasKey { get; private set; }
    public static Hotkey MatchPanelKey { get; private set; }
    public static Hotkey HelpersKey { get; private set; }
    public static ConfigEntry<bool> HelpersVisible { get; private set; }

    /// <summary>
    /// Reads the settings. The missing ones are added to the file with their defaults.
    /// </summary>
    public static void Load(ConfigFile config)
    {
        WindowKey = new Hotkey(config.Bind("General", "ConfigWindowKey", Key.F11, "Opens or closes the configuration window."));

        AutoTitle = config.Bind("Match", "AutoTitle", true, "Titles the match by the map's name.");
        CustomTitle = config.Bind("Match", "CustomTitle", "", "The match's title when it is not automatic.");

        ScreenCanvasKey = new Hotkey(config.Bind("Apps", "ScreenCanvasKey", Key.F1, "Shows or hides the screen canvas."));
        MinimapCanvasKey = new Hotkey(config.Bind("Apps", "MinimapCanvasKey", Key.F2, "Shows or hides the minimap canvas."));
        MatchPanelKey = new Hotkey(config.Bind("Apps", "MatchPanelKey", Key.F3, "Shows or hides the match panel."));
        HelpersKey = new Hotkey(config.Bind("Apps", "HelpersKey", Key.F7, "Shows or hides the canvases' key guides."));
        HelpersVisible = config.Bind("Apps", "HelpersVisible", true, "Whether the canvases' key guides are shown.");

        return;
    }
}
