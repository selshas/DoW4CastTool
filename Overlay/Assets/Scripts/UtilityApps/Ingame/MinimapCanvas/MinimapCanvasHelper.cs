using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinimapCanvasHelper : Helper
{
    public MinimapCanvas MinimapCanvas;

    public GameObject PenColorTemplete;

    private void Awake()
    {
        var colors = MinimapCanvas.GetPenColors();

        var parentTransform = PenColorTemplete.transform.parent;
        for (var i = 0; i < colors.Count; i++)
        {
            var color = colors[i];

            var intance = Instantiate(PenColorTemplete, parentTransform);
            intance.name = $"{color.Label}({i + 1})";
            intance.GetComponent<RawImage>().color = color.Color;
            intance.GetComponentInChildren<TextMeshProUGUI>().text = $"{i + 1}";
        }

        DestroyImmediate(PenColorTemplete);
    }
}
