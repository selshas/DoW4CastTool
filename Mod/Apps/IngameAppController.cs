using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Shows and hides the apps by their toggles (paired by index) and hotkeys.
/// </summary>
public class IngameAppController : UIElement
{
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
            toggles[i].SetIsOnWithoutNotify(app.IsActive);
            toggles[i].onValueChanged.AddListener((Action<bool>)(active => SetAppActive(app, active)));
        }

        return;
    }

    /// <summary>
    /// Gives the canvases the gate which tells whether a click is theirs.
    /// </summary>
    public void SetInputGate(InputGate inputGate)
    {
        foreach (var canvas in apps.OfType<DrawableCanvas>())
            canvas.InputGate = inputGate;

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
    {
        var app = apps.OfType<T>().First();
        SetAppActive(app, !app.IsActive);

        return;
    }

    /// <summary>
    /// Shows or hides the app, its toggle following. Showing it hides the others of its exclusion group.
    /// </summary>
    private void SetAppActive(UtilityAppBase app, bool active)
    {
        app.GameObject.SetActive(active);
        toggles[apps.IndexOf(app)].SetIsOnWithoutNotify(active);
        if (!active)
            return;

        app.OnActivated();

        if (app.ExclusionGroup < 0)
            return;

        foreach (var other in apps.Where(other => (other != app) && (other.ExclusionGroup == app.ExclusionGroup)))
            SetAppActive(other, false);

        return;
    }
}
