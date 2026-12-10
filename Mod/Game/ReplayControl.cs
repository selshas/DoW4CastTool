using KingArt.Application;
using KingArt.TimeScale;
using KingArt.Ui.Public.MVVM;

namespace DoW4CastTool.Mod;

/// <summary>
/// Pauses a replay and changes its speed by the hotkeys. Nothing in a live match.
/// </summary>
public class ReplayControl : ModFunction
{
    private const string GameMenuState = "InGameMenu"; // Of the game's UI, while its Esc menu is open.

    /// <summary>
    /// Nothing to set up.
    /// </summary>
    public override void Activate() { }

    /// <summary>
    /// Nothing to undo: the game resets the pause and the speed by itself when the replay is left.
    /// </summary>
    public override void Deactivate() { }

    /// <summary>
    /// Handles the hotkeys.
    /// </summary>
    public override void Update()
    {
        if (ConfigWindow.IsTyping || !GameMatchReader.IsReplay)
            return;

        var timeScaleManager = GameMatchReader.Game.Cast<ServiceGame>()._timescaleManager;
        if (ModConfig.SlowerKey.IsPressed())
            timeScaleManager.ToggleSpeedDown();
        if (ModConfig.FasterKey.IsPressed())
            timeScaleManager.ToggleSpeedUp();
        if (ModConfig.ResetSpeedKey.IsPressed())
            timeScaleManager.SetDefaultSpeed();
        if (ModConfig.PauseKey.IsPressed())
            TogglePause(timeScaleManager);

        return;
    }

    /// <summary>
    /// Pauses as the Dow4Replays mod does: not as the game's pause button, which dims the screen. Releases a pause by any of them.
    /// The game's other pauses (e.g. its Esc menu) are left to it.
    /// </summary>
    private static void TogglePause(ITimeScaleManager timeScaleManager)
    {
        if (WindowViewModel.UiStateMachine.CurrentStateId == GameMenuState)
            return;

        if (!timeScaleManager.IsPaused)
        {
            timeScaleManager.SetGamePause(true);
            return;
        }

        timeScaleManager.SetGamePause(false);
        if (timeScaleManager.CurrentCauses == PauseCause.PauseFeature) // Still paused, by the game's pause button.
            timeScaleManager.Resume(PauseCause.PauseFeature);

        return;
    }
}
