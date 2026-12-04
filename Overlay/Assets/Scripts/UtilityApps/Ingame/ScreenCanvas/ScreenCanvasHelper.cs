using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScreenCanvasHelper : Helper
{
    public ScreenCanvas ScreenCanvas;

    public GameObject PenColorTemplete;
    private UIItemList<PaletteColor> penColorItems;

    protected override void Awake()
    {
        base.Awake();

        penColorItems = new UIItemList<PaletteColor>(PenColorTemplete.transform.parent, ScreenCanvas.GetPenColors(), (child, color, i) =>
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
        penColorItems.UpdateItems(ScreenCanvas.GetPenColors());

        return;
    }

} // end of class