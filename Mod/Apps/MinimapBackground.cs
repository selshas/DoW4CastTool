using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DoW4CastTool.Mod;

/// <summary>
/// The minimap canvas's background: the map's image on black, with the playable area's border, its outside darkened.
/// </summary>
public class MinimapBackground
{
    private const string ShaderPath = "Assets/Resources/Shaders/Canvas/shd_minimap.shader";
    private const string PlaceholderPath = "Shared/Images/NotFound.png";

    private static readonly int AreaTexId = Shader.PropertyToID("_AreaTex");
    private static readonly int HasAreaId = Shader.PropertyToID("_HasArea");

    private readonly RawImage image;
    private readonly Material material;
    private Texture2D areaTexture; // Null without a border.

    public MinimapBackground(RawImage image)
    {
        this.image = image;
        material = new Material(ModAssets.Load<Shader>(ShaderPath))
        {
            hideFlags = HideFlags.HideAndDontSave, // Kept when the game unloads its unused assets between scenes.
        };
        image.material = material;

        return;
    }

    /// <summary>
    /// Shows the map. Null: the placeholder image.
    /// </summary>
    public void Show(MapData mapData)
    {
        image.texture = mapData?.Texture ?? ModFolder.LoadTexture(PlaceholderPath);
        image.uvRect = mapData?.UVRect ?? MapData.FullImage;

        ShowBorder(mapData);

        return;
    }

    /// <summary>
    /// Shows the border of the map's playable area. None for null, or a map without one.
    /// </summary>
    private void ShowBorder(MapData mapData)
    {
        Object.Destroy(areaTexture);
        areaTexture = null;

        if (mapData != null && mapData.Perimeter.Count > 0)
        {
            areaTexture = PlayableAreaTexture.Create(
                ToUV(mapData.Perimeter),
                mapData.Obstacles.Select(ToUV).ToList(),
                mapData.StartPoints.Select(startPoint => ToUV(startPoint.Position)).ToList());
        }

        material.SetTexture(AreaTexId, areaTexture);
        material.SetFloat(HasAreaId, (areaTexture != null) ? 1.0f : 0.0f);

        return;
    }

    /// <summary>
    /// Converts the polygon's corners to the texture's UV.
    /// </summary>
    private Vector2[] ToUV(List<Vector2> polygon) => polygon.Select(ToUV).ToArray();

    /// <summary>
    /// Converts a position on the map (see MapData) to the texture's UV.
    /// </summary>
    private Vector2 ToUV(Vector2 position)
    {
        var uvRect = image.uvRect;

        return new Vector2(uvRect.x + (position.x * uvRect.width), uvRect.y + ((1.0f - position.y) * uvRect.height));
    }
}
