using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Shows and hides the apps by their toggles (paired by index) and hotkeys.
/// </summary>
public class IngameAppController : UIElement
{
    private const float ToggleOnAlpha = 1.0f;
    private const float ToggleOffAlpha = 0.4f;

    public List<UtilityAppBase> apps;
    public RectTransform appTogglesRoot;

    private Toggle[] toggles;

    /// <summary>
    /// Connects the toggles to the apps.
    /// </summary>
    public override void Initialize()
    {
        toggles = appTogglesRoot.GetComponentsInChildren<Toggle>(true);
        for (var i = 0; i < apps.Count; i++)
        {
            var app = apps[i];
            toggles[i].gameObject.AddComponent<CanvasGroup>();
            ShowState(toggles[i], app.IsActive);
            toggles[i].onValueChanged.AddListener((Action<bool>)(active => SetAppActive(app, active)));
        }

        ModConfig.AppPanelVisible.SettingChanged += OnAppPanelVisibleChanged;
        ShowAppPanel();

        ModConfig.HelpersVisible.SettingChanged += OnHelpersVisibleChanged;
        ShowHelpers();

        return;
    }

    /// <summary>
    /// Gives the canvases the gate which tells whether a click is theirs.
    /// </summary>
    public void SetInputGate(InputGate inputGate)
    {
        foreach (var canvas in apps.OfType<DrawableCanvas>())
            canvas.InputGate = inputGate;

        inputGate.DrawSurface = apps.OfType<MinimapCanvas>().First().Transform_TargetCanvas;

        return;
    }

    /// <summary>
    /// Handles the hotkeys, then updates the shown apps.
    /// </summary>
    public void Update()
    {
        if (ModConfig.ScreenCanvasKey.IsPressed())
            ToggleApp<ScreenCanvas>();
        if (ModConfig.MinimapCanvasKey.IsPressed())
            ToggleApp<MinimapCanvas>();
        if (ModConfig.MatchPanelKey.IsPressed())
            ToggleApp<MatchPanel>();
        if (ModConfig.HelpersKey.IsPressed())
            ModConfig.HelpersVisible.Value = !ModConfig.HelpersVisible.Value;
        if (Keyboard.current.tabKey.wasPressedThisFrame && !ConfigWindow.IsTyping)
            SwitchCanvas();

        foreach (var app in apps.Where(app => app.IsActive))
            app.Update();

        return;
    }

    /// <summary>
    /// Returns whether an app of the type is shown.
    /// </summary>
    public bool IsAnyActive<T>() where T : UtilityAppBase
        => apps.OfType<T>().Any(app => app.IsActive);

    /// <summary>
    /// Shows the app of the type if hidden, hides it if shown.
    /// </summary>
    public void ToggleApp<T>() where T : UtilityAppBase
        => SetAppActive<T>(!IsAnyActive<T>());

    /// <summary>
    /// Shows or hides the app of the type.
    /// </summary>
    public void SetAppActive<T>(bool active) where T : UtilityAppBase
        => SetAppActive(apps.OfType<T>().First(), active);

    /// <summary>
    /// Shows or hides the app, its toggle following. Showing it hides the others of its exclusion group.
    /// </summary>
    private void SetAppActive(UtilityAppBase app, bool active)
    {
        app.GameObject.SetActive(active);
        ShowState(toggles[apps.IndexOf(app)], active);
        if (!active)
            return;

        app.OnActivated();

        if (app.ExclusionGroup < 0)
            return;

        foreach (var other in apps.Where(other => (other != app) && (other.ExclusionGroup == app.ExclusionGroup)))
            SetAppActive(other, false);

        return;
    }

    /// <summary>
    /// Shows on the toggle whether its app is on.
    /// </summary>
    private static void ShowState(Toggle toggle, bool isOn)
    {
        toggle.SetIsOnWithoutNotify(isOn);
        toggle.GetComponent<CanvasGroup>().alpha = (isOn)
            ? ToggleOnAlpha
            : ToggleOffAlpha;

        return;
    }

    /// <summary>
    /// Switches between the two canvases. Nothing while neither is shown.
    /// </summary>
    private void SwitchCanvas()
    {
        if (IsAnyActive<ScreenCanvas>())
            SetAppActive<MinimapCanvas>(true);
        else if (IsAnyActive<MinimapCanvas>())
            SetAppActive<ScreenCanvas>(true);

        return;
    }

    /// <summary>
    /// Shows or hides the panel of the toggles as changed in the configuration.
    /// </summary>
    private void OnAppPanelVisibleChanged(object sender, EventArgs arguments) => ShowAppPanel();

    /// <summary>
    /// Shows or hides the panel of the toggles, as configured. The hotkeys work either way.
    /// </summary>
    private void ShowAppPanel() => GameObject.SetActive(ModConfig.AppPanelVisible.Value);

    /// <summary>
    /// Shows or hides the helpers as changed in the configuration.
    /// </summary>
    private void OnHelpersVisibleChanged(object sender, EventArgs arguments) => ShowHelpers();

    /// <summary>
    /// Shows or hides the helpers of every canvas at once, as configured.
    /// </summary>
    private void ShowHelpers()
    {
        foreach (var canvas in apps.OfType<DrawableCanvas>())
            canvas.Helper.GameObject.SetActive(ModConfig.HelpersVisible.Value);

        return;
    }
}
