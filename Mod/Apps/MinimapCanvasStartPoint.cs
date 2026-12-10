using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// A start point's marker on the minimap.
/// </summary>
public class MinimapCanvasStartPoint : UIElement
{
    private const string SpriteSheetPath = "Assets/Resources/Textures/StartPoint.png"; // Its labels: StartPoint_Label_Player_0 ~ 5 (A ~ F).

    public Image colorMaskImage;
    public Image labelImage;

    /// <summary>
    /// Fills the marker with the colour, and labels it with the letter of the index (0: A, 1: B...). Past the last letter: no label.
    /// </summary>
    public void SetData(Color color, int index)
    {
        colorMaskImage.color = color;

        var label = ModAssets.LoadSprites(SpriteSheetPath).FirstOrDefault(sprite => sprite.name == $"StartPoint_Label_Player_{index}");
        labelImage.sprite = label;
        labelImage.enabled = (label != null);

        return;
    }
}
