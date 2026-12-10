using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace DoW4CastTool.Mod;

/// <summary>
/// A keyboard key set in the config.
/// </summary>
public class Hotkey
{
    private readonly ConfigEntry<Key> entry;

    public Hotkey(ConfigEntry<Key> entry) => this.entry = entry;

    /// <summary>
    /// Returns whether the key went down this frame. Never for Key.None, which turns the hotkey off.
    /// </summary>
    public bool IsPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || entry.Value == Key.None)
            return false;

        return keyboard[entry.Value].wasPressedThisFrame;
    }

    /// <summary>
    /// Returns the key's name.
    /// </summary>
    public override string ToString() => entry.Value.ToString();
}
