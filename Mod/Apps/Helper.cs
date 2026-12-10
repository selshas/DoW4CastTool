using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// The guide of a canvas's keys, with the pen colours. Foldable: folding one folds them all.
/// </summary>
public abstract class Helper : UIElement
{
    private static event Action<bool> FoldingChanged;

    public Toggle foldingToggle;
    public GameObject foldableArea;

    protected abstract GameObject PenColorPrototype { get; }

    private UIItemList<GameObject> penColorItems;

    /// <summary>
    /// Follows the shared folding, and the match's colours.
    /// </summary>
    public override void Initialize()
    {
        foldingToggle.onValueChanged.AddListener((Action<bool>)(unfolded => FoldingChanged(unfolded)));
        FoldingChanged += SetFolding;
        SetFolding(true);

        penColorItems = UIItemList.Create(PenColorPrototype);
        MatchDataManager.MatchDataChanged += ShowPenColors;
        MatchDataManager.PlayerColorsChanged += ShowPenColors;

        return;
    }

    /// <summary>
    /// Folds or unfolds this helper, its toggle following.
    /// </summary>
    private void SetFolding(bool unfolded)
    {
        foldingToggle.SetIsOnWithoutNotify(unfolded);
        foldableArea.SetActive(unfolded);

        return;
    }

    /// <summary>
    /// Shows the pen colours of the match with their keys.
    /// </summary>
    private void ShowPenColors(MatchData matchData)
    {
        penColorItems.Show(DrawableCanvas.GetPenColors(), (item, color, index) =>
        {
            item.GetComponent<RawImage>().color = color;
            item.GetComponentInChildren<TextMeshProUGUI>(true).text = $"{index + 1}";
        });

        return;
    }
}

/// <summary>
/// The screen canvas's guide.
/// </summary>
public class ScreenCanvasHelper : Helper
{
    public GameObject PenColorTemplete;

    protected override GameObject PenColorPrototype => PenColorTemplete;
}

/// <summary>
/// The minimap canvas's guide.
/// </summary>
public class MinimapCanvasHelper : Helper
{
    public GameObject penColorTemplete;

    protected override GameObject PenColorPrototype => penColorTemplete;
}
