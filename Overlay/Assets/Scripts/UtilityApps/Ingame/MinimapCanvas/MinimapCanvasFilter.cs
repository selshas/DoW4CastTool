using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The minimap canvas's filter of points: a toggle per type, telling whether that type is shown (MinimapCanvas shows or hides it).
/// The types: the start points (StartPoints), and the strategic points' (see StrategicPoint). The victory point toggle is shown for
/// Domination only, the game mode with victory points.
/// </summary>
public class MinimapCanvasFilter : MonoBehaviour
{
    public const string StartPoints = "startPoint"; // The start points' type in the filter (mapData.json gives them none).

    private const string DominationGameMode = "Domination"; // As GameModes.json names it.

    public Toggle StartPointsToggle;
    public Toggle RequisitionsToggle;
    public Toggle PowersToggle;
    public Toggle VictoryPointsToggle;

    // A point type (StartPoints, or a StrategicPoint type) and whether it is now shown, when its toggle changes.
    public event Action<string, bool> FilterChanged;

    /// <summary>
    /// Raises FilterChanged with each toggle's type when it changes.
    /// </summary>
    private void Awake()
    {
        StartPointsToggle.onValueChanged.AddListener(shown => FilterChanged?.Invoke(StartPoints, shown));
        RequisitionsToggle.onValueChanged.AddListener(shown => FilterChanged?.Invoke(StrategicPoint.Requisition, shown));
        PowersToggle.onValueChanged.AddListener(shown => FilterChanged?.Invoke(StrategicPoint.Power, shown));
        VictoryPointsToggle.onValueChanged.AddListener(shown => FilterChanged?.Invoke(StrategicPoint.VictoryPoint, shown));

        return;
    }

    /// <summary>
    /// Returns whether the point type is shown: its toggle is on. An unknown type throws.
    /// </summary>
    public bool IsShown(string pointType)
    {
        var toggle = pointType switch
        {
            StartPoints => StartPointsToggle,
            StrategicPoint.Requisition => RequisitionsToggle,
            StrategicPoint.Power => PowersToggle,
            StrategicPoint.VictoryPoint => VictoryPointsToggle,
            _ => throw new ArgumentException($"[{nameof(MinimapCanvasFilter)}] No filter for the point type '{pointType}'."),
        };

        return toggle.isOn;
    }

    /// <summary>
    /// Shows the toggles of the game mode's strategic points: the victory point toggle for Domination only. Null: no match.
    /// </summary>
    public void SetGameMode(string gameMode)
    {
        VictoryPointsToggle.gameObject.SetActive(gameMode == DominationGameMode);

        return;
    }

} // end of class
