using System;
using UnityEngine;
using UnityEngine.UI;

public class MinimapCanvasStartPoint : MonoBehaviour
{
    private const string SpriteSheetPath = "Textures/StartPoint"; // In Resources. Its labels: StartPoint_Label_Player_0 ~ 5 (A ~ F).

    private static Sprite[] sprites;

    public Image baseImage;
    public Image colorMaskImage;
    public Image labelImage;

    /// <summary>
    /// Fills the marker with the colour, and labels it with the letter of the start point's index (0: A, 1: B...).
    /// </summary>
    public void SetData(Color color, int playerIndex)
    {
        colorMaskImage.color = color;
        labelImage.sprite = GetLabelSprite(playerIndex);

        return;
    }

    /// <summary>
    /// Returns the label sprite of the index from the sprite sheet. A missing one throws: the sprite sheet does not have the label.
    /// </summary>
    private static Sprite GetLabelSprite(int index)
    {
        sprites ??= Resources.LoadAll<Sprite>(SpriteSheetPath);

        var spriteName = $"StartPoint_Label_Player_{index}";
        var sprite = Array.Find(sprites, candidate => candidate.name == spriteName);
        if (sprite == null)
            throw new MissingReferenceException($"[{nameof(MinimapCanvasStartPoint)}] No label sprite '{spriteName}' in 'Resources/{SpriteSheetPath}'.");

        return sprite;
    }

} // end of class
