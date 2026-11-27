using UnityEngine;
using static GlobalInputSystem;
using DeviceType = GlobalInputSystem.DeviceType;
using KeyCode = SharpHook.Data.KeyCode;

public class OutgameAppController : AppController
{
    public static OutgameAppController Instance { get; private set; }

    [SerializeField] private GameObject terminationOverlay;
    private RingGauge terminationGauge;

    public float timeToTriggerQuitting = 0.5f;
    public float timeToHoldToQuit = 2.0f;
    protected float timer_quit = 0.0f;

    public bool IsInteractable
        => GetComponentInParent<Canvas>().GetComponent<CanvasGroup>().interactable;

    /// <summary>
    /// Registers the singleton instance, initializes overlays, and wires toggle listeners.
    /// </summary>
    protected void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        terminationOverlay.SetActive(false);
        terminationGauge = terminationOverlay.GetComponentInChildren<RingGauge>(true);
        InitializeToggles();

        return;
    }

    /// <summary>
    /// Registers hotkey bindings for outgame app toggling and quit.
    /// </summary>
    public override void InitializeInputs()
    {
        #region App Switching

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF1,
            InputState.Pressed,
            (self) => 
            {
                if (!IsInteractable)
                    return;

                ToggleApp<MatchSetup>();
            }
        );

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF2,
            InputState.Pressed,
            (self) =>
            {
                if (!IsInteractable)
                    return;

                ToggleApp<KnownPlayerListManager>();
            }
        );

        #endregion App Switching


        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcTab,
            InputState.Pressed,
            (self) =>
            {
                appTogglesRoot.gameObject.SetActive(!appTogglesRoot.gameObject.activeSelf);
                appsRoot.gameObject.SetActive(appTogglesRoot.gameObject.activeSelf);
            }
        );


        #region Exit Command

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcPause,
            InputState.Released,
            (self) =>
            {
                if (!IsInteractable)
                    return;

                timer_quit = 0.0f;
                terminationOverlay.SetActive(false);
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcPause,
            InputState.Hold,
            (self) =>
            {
                if (!IsInteractable)
                    return;

                timer_quit += Time.deltaTime;

                if (timer_quit < timeToTriggerQuitting)
                    return;

                var t = (timer_quit - timeToTriggerQuitting);
                terminationOverlay.SetActive(true);
                terminationGauge.FillAmount = t / timeToHoldToQuit;

                if (t >= timeToHoldToQuit)
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }

                return;
            }
        );

        #endregion Exit Command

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