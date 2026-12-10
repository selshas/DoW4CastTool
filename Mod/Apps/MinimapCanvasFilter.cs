using System;
using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// The minimap canvas's filter: a toggle per kind of points, showing or hiding them.
/// </summary>
public class MinimapCanvasFilter : UIElement
{
    public Toggle StartPointsToggle;
    public Toggle RequisitionsToggle;
    public Toggle PowersToggle;
    public Toggle VictoryPointsToggle;

    /// <summary>
    /// Connects the toggles to the canvas's containers of the points.
    /// </summary>
    public void Connect(MinimapCanvas canvas)
    {
        Connect(StartPointsToggle, canvas.StartPointsRoot);
        Connect(RequisitionsToggle, canvas.RequisitionsRoot);
        Connect(PowersToggle, canvas.PowersRoot);
        Connect(VictoryPointsToggle, canvas.VictoryPointsRoot);

        return;
    }

    /// <summary>
    /// Shows the victory point toggle for Domination only, the game mode with victory points.
    /// </summary>
    public void SetGameMode(string gameMode)
        => VictoryPointsToggle.gameObject.SetActive(gameMode == GameMode.Domination);

    /// <summary>
    /// Makes the container follow the toggle.
    /// </summary>
    private static void Connect(Toggle toggle, RectTransform pointsRoot)
    {
        pointsRoot.gameObject.SetActive(toggle.isOn);
        toggle.onValueChanged.AddListener((Action<bool>)(shown => pointsRoot.gameObject.SetActive(shown)));

        return;
    }
}
