using System.Linq;
using UnityEngine;
using static GlobalInputSystem;
using DeviceType = GlobalInputSystem.DeviceType;
using KeyCode = SharpHook.Data.KeyCode;

public class IngameAppController : AppController
{
    public static IngameAppController Instance { get; private set; }

    private bool helpersVisible = true;

    /// <summary>
    /// Registers the singleton instance and wires toggle listeners.
    /// </summary>
    protected void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeToggles();

        return;
    }

    /// <summary>
    /// Registers hotkey bindings for ingame app toggling. Quitting is the close button's (see AppCloseButton).
    /// </summary>
    public override void InitializeInputs()
    {
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF1,
            InputState.Pressed,
            (self) =>
            {
                ToggleApp<ScreenCanvas>();
                GetApp<ScreenCanvas>().Clear();
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF2,
            InputState.Pressed,
            (self) => ToggleApp<MinimapCanvas>()
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF3,
            InputState.Pressed,
            (self) => ToggleApp<MatchPanel>()
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF7,
            InputState.Pressed,
            (self) => ToggleHelpers()
        );

        return;
    }

    /// <summary>
    /// Shows or hides the helpers of every canvas at once, the inactive ones included.
    /// </summary>
    private void ToggleHelpers()
    {
        helpersVisible = !helpersVisible;

        foreach (var canvas in apps.OfType<DrawableCanvas>())
            canvas.Helper.gameObject.SetActive(helpersVisible);

        return;
    }

    /// <summary>
    /// Clears the singleton instance on destroy.
    /// </summary>
    protected override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        base.OnDestroy();

        return;
    }

}