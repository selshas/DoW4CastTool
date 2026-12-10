using System;
using KingArt.Data;
using KingArt.Ui.Public.MVVM;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// Reads the heroes' portraits from the game: the square unit cards.
/// </summary>
public static class GamePortraitReader
{
    private const string AtlasSeparator = "$$"; // Between the atlas and the sprite in an image's name.

    /// <summary>
    /// Returns the portrait of the hero by its identifier, as its sub-faction's when that has its own. Null when the game has none.
    /// </summary>
    public static Portrait Read(string heroIdentifier, string subFactionId)
    {
        var entries = UIEntityData.GetAllEntries(heroIdentifier);
        var data = (entries.Count > 0)
            ? entries[0].TryCast<UIEntityData>()
            : null;
        if (data == null)
            throw new InvalidOperationException($"The game has no UI data of '{heroIdentifier}'.");

        var imageName = (!string.IsNullOrEmpty(subFactionId))
            ? data.GetSpecificSquareSubFactionUnitCard(subFactionId)
            : "";
        if (string.IsNullOrEmpty(imageName))
            imageName = data.CardSquareIdentifier;

        var sprite = LoadSprite(imageName);
        if (sprite == null)
            throw new InvalidOperationException($"The game has no image '{imageName}' of '{heroIdentifier}'.");

        var texture = sprite.texture;
        var rect = sprite.textureRect;

        return new Portrait
        {
            Texture = texture,
            UVRect = new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height),
        };
    }

    /// <summary>
    /// Loads the image by its name, as the game's UI does: "{atlas}$${sprite}", or "{sprite}".
    /// </summary>
    private static Sprite LoadSprite(string imageName)
    {
        if (string.IsNullOrEmpty(imageName))
            return null;

        var names = imageName.Split(AtlasSeparator);

        return (names.Length == 2)
            ? ImageBinding.SpriteAtlasPool.Retrieve(names[0])?.GetSprite(names[1])
            : ImageBinding.SpritePool.Retrieve(imageName);
    }
}
