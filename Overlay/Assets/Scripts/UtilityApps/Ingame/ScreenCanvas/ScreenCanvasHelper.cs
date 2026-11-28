using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScreenCanvasHelper : Helper
{
    public ScreenCanvas ScreenCanvas;

    public GameObject FoldableArea;

    public GameObject PenColorTemplete;

    private void Awake()
    {
        new UIItemList<PaletteColor>(PenColorTemplete.transform.parent, ScreenCanvas.GetPenColors(), (child, color, i) =>
        {
            child.name = $"{color.Label}({i + 1})";
            child.GetComponent<RawImage>().color = color.Color;
            child.GetComponentInChildren<TextMeshProUGUI>().text = $"{i + 1}";
        });

        return;
    }

    public void SetFolding(bool unfolded)
    {
        FoldableArea.SetActive(unfolded);

        return;
    }

} // end of class