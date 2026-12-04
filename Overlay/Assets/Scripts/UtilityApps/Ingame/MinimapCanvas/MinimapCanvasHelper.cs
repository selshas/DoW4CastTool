using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinimapCanvasHelper : Helper
{
    public MinimapCanvas minimapCanvas;

    public GameObject penColorTemplete;
    private UIItemList<PaletteColor> penColorItems;

    protected override void Awake()
    {
        base.Awake();

        penColorItems = new UIItemList<PaletteColor>(penColorTemplete.transform.parent, minimapCanvas.GetPenColors(), (child, color, i) =>
        {
            child.name = $"{color.Label}({i + 1})";
            child.GetComponent<RawImage>().color = color.Color;
            child.GetComponentInChildren<TextMeshProUGUI>().text = $"{i + 1}";
        });

        MatchDataManager.MatchDataChanged += ShowPenColors;

        return;
    }

    protected override void OnDestroy()
    {
        MatchDataManager.MatchDataChanged -= ShowPenColors;

        base.OnDestroy();

        return;
    }

    /// <summary>
    /// Shows the pen colour keys of the new match's palette (see DrawableCanvas.GetPenColors).
    /// </summary>
    private void ShowPenColors(MatchData matchData)
    {
        penColorItems.UpdateItems(minimapCanvas.GetPenColors());

        return;
    }

} // end of class