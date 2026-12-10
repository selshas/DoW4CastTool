using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// The players' units and buildings on the minimap, in their colours: discs for units, stars for heroes, squares for buildings.
/// </summary>
public class MinimapCanvasEntities
{
    private const float UnitSize = 20.0f;
    private const float HeroSize = 48.0f;
    private const float BuildingSize = 28.0f;

    private const float ConstructionAlpha = 0.5f;

    private readonly RectTransform minimap;
    private readonly Layer buildingLayer;
    private readonly Layer unitLayer;
    private Quaternion uprightRotation = Quaternion.identity;

    // Markers drawn together.
    private class Layer
    {
        public Transform Root;
        public List<Image> Markers = new List<Image>();
        public int ShownCount;
    }

    /// <summary>
    /// Creates the layers among the map's points: the buildings below them, the units above.
    /// </summary>
    public MinimapCanvasEntities(RectTransform minimap, Transform pointsRoot)
    {
        this.minimap = minimap;
        buildingLayer = CreateLayer("Buildings", pointsRoot);
        buildingLayer.Root.SetAsFirstSibling();
        unitLayer = CreateLayer("Units", pointsRoot);

        return;
    }

    /// <summary>
    /// Shows the entities.
    /// </summary>
    public void Show(List<MapEntity> entities)
    {
        buildingLayer.ShownCount = 0;
        unitLayer.ShownCount = 0;
        foreach (var entity in entities)
            ShowEntity(entity);

        HideRest(buildingLayer);
        HideRest(unitLayer);

        return;
    }

    /// <summary>
    /// Turns every marker to the rotation: upright on the turned minimap.
    /// </summary>
    public void SetRotation(Quaternion rotation)
    {
        uprightRotation = rotation;
        buildingLayer.Markers.ForEach(marker => marker.rectTransform.localRotation = rotation);
        unitLayer.Markers.ForEach(marker => marker.rectTransform.localRotation = rotation);

        return;
    }

    /// <summary>
    /// Creates a layer, on a canvas of its own: its markers moving do not make the rest of the UI be drawn anew.
    /// </summary>
    private static Layer CreateLayer(string name, Transform parent)
    {
        var rectTransform = new GameObject(name).AddComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.gameObject.AddComponent<Canvas>(); // Once it has its parent: on its own it would be a screen's canvas.
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        return new Layer
        {
            Root = rectTransform,
        };
    }

    /// <summary>
    /// Shows the entity by the layer's next marker.
    /// </summary>
    private void ShowEntity(MapEntity entity)
    {
        var (layer, sprite, size) = entity.Type switch
        {
            MapEntityType.Building => (buildingLayer, MarkerSprites.Square, BuildingSize),
            MapEntityType.Hero => (unitLayer, MarkerSprites.Star, HeroSize),
            _ => (unitLayer, MarkerSprites.Disc, UnitSize),
        };

        if (layer.ShownCount == layer.Markers.Count)
            layer.Markers.Add(MinimapMarkers.Create(layer.Root, sprite, size));

        var color = MinimapMarkers.GetPlayerColor(entity.SlotId) ?? Color.white;
        if (entity.UnderConstruction)
            color.a = ConstructionAlpha;

        var marker = layer.Markers[layer.ShownCount++];
        marker.gameObject.SetActive(true);
        marker.sprite = sprite;
        marker.color = color;
        marker.rectTransform.sizeDelta = new Vector2(size, size);
        marker.rectTransform.localRotation = uprightRotation;
        MinimapMarkers.Place(marker.rectTransform, entity.Position, minimap);

        return;
    }

    /// <summary>
    /// Hides the layer's markers left unused.
    /// </summary>
    private static void HideRest(Layer layer)
    {
        for (var i = layer.ShownCount; i < layer.Markers.Count; i++)
            layer.Markers[i].gameObject.SetActive(false);

        return;
    }
}
