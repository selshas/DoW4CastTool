using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's entry point, loaded by BepInEx at the game's start: sets the core up, and starts the runner which drives it.
/// </summary>
[BepInPlugin(Guid, "DoW4 Cast Tool", "0.3.0")]
public class Plugin : BasePlugin
{
    private const string Guid = "dow4casttool.mod"; // Also names the config file (see ModConfig).

    public static ManualLogSource Logger { get; private set; }

    /// <summary>
    /// Creates the core with its functions, and its runner. The mod stays off until the overlay is toggled in the configuration window.
    /// </summary>
    public override void Load()
    {
        Logger = Log;
        ModConfig.Load(Config);
        ClickHandler.Register();

        ModRunner.Core = new ModCore(new List<ModFunction>
        {
            new OverlayUI(),
            new ReplayControl(),
        });
        AddComponent<ModRunner>();

        Log.LogInfo($"Loaded. Press {ModConfig.WindowKey} for the configuration window.");

        return;
    }
}
