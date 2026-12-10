using System;
using System.Collections.Generic;

namespace DoW4CastTool.Mod;

/// <summary>
/// Turns the mod's functions on and off with the toggle key, and updates them while they are on.
/// A failing function turns the mod off and is logged: it must not disturb the game.
/// </summary>
public class ModCore
{
    private readonly List<ModFunction> functions;

    public bool Active { get; private set; }

    public ModCore(List<ModFunction> functions) => this.functions = functions;

    /// <summary>
    /// Handles the toggle key, then updates the functions while the mod is on.
    /// </summary>
    public void Update()
    {
        try
        {
            if (ModConfig.ToggleKey.IsPressed())
                SetActive(!Active);

            if (Active)
                functions.ForEach(function => function.Update());
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Turned off by an error: {exception}");
            SetInactive();
        }

        return;
    }

    /// <summary>
    /// Turns the mod on or off.
    /// </summary>
    private void SetActive(bool active)
    {
        if (!active)
        {
            SetInactive();
            return;
        }

        Active = true;
        functions.ForEach(function => function.Activate());
        Plugin.Logger.LogInfo("On");

        return;
    }

    /// <summary>
    /// Turns every function off, even when one of them fails to.
    /// </summary>
    private void SetInactive()
    {
        Active = false;
        foreach (var function in functions)
        {
            try
            {
                function.Deactivate();
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogError($"{function.GetType().Name} failed to turn off: {exception}");
            }
        }

        Plugin.Logger.LogInfo("Off");

        return;
    }
}
