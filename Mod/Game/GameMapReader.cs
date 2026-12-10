using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using KingArt.BattleLib.Entities;
using KingArt.BattleLib.Factions;
using KingArt.BattleLib.Navigation;
using KingArt.UI.DataBindingItems.InGameHud;
using KingArt.UI.ViewModels;
using KingArt.UI.Views;
using UnityEngine;
using UnityEngine.UI;
using Vectrics;
using Rect = UnityEngine.Rect;

namespace DoW4CastTool.Mod;

/// <summary>
/// Reads the map from the minimap of the game's HUD: its image, its area in the world, and its points.
/// </summary>
public static class GameMapReader
{
    private const int MinImageSize = 256; // Smaller textures are not a map.

    // The map on the game's minimap, and the canvas it is on (asked once: a hidden graphic has no canvas).
    private static Graphic mapGraphic;
    private static Transform mapCanvas;

    /// <summary>
    /// Reads the map. Null until the HUD is there; throws when its minimap is not as expected.
    /// </summary>
    public static MapData Read()
    {
        var view = FindHud();
        var minimap = FindViewModel(view)?.MiniMapModule;
        if (minimap == null)
            return null;

        var area = minimap._perimeterRect;
        if (area.width <= 0.0f || area.height <= 0.0f)
            return null;

        var map = new MapData();
        GameEntityReader.Connect(minimap, area);
        mapGraphic = FindMapGraphic(view.transform);
        mapCanvas = mapGraphic.GetComponentInParent<Canvas>(true).rootCanvas.transform;
        ReadImage(mapGraphic, map);
        TryRead("the playable area", () => ReadPlayableArea(area, map));
        TryRead("the start points", () => ReadStartPoints(minimap, area, map));

        var readEntities = new HashSet<int>();
        ReadPoints(minimap, minimap.ConquerableIndicators, area, map, readEntities);
        ReadPoints(minimap, minimap.CapturePointIndicators, area, map, readEntities);
        Plugin.Logger.LogInfo($"Minimap: image '{minimap.MiniMapImage}' as '{map.Texture.name}' {map.Texture.width}x{map.Texture.height} {map.UVRect}, area {area}, rotation {ReadRotation()}; the game's: camera {minimap.CameraRotation}, start camera {minimap._startCameraRotation}, north button {minimap.NorthButtonRotation}, frame {minimap.MiniMapFrameRotation}.");

        return map;
    }

    /// <summary>
    /// Reads the rotation the game's minimap is shown at now, in degrees clockwise. 0 without one.
    /// </summary>
    public static float ReadRotation()
    {
        if (mapGraphic == null)
            return 0.0f;

        var rotation = Quaternion.Inverse(mapCanvas.rotation) * mapGraphic.transform.rotation;

        return -rotation.eulerAngles.z; // Unity's z turns counter-clockwise.
    }

    /// <summary>
    /// Returns the HUD in the scene, or null.
    /// </summary>
    private static InGameHudView FindHud()
    {
        foreach (var found in Resources.FindObjectsOfTypeAll(Il2CppType.Of<InGameHudView>()))
        {
            var view = found.Cast<InGameHudView>();
            if (view.gameObject.scene.IsValid()) // Not its prefab.
                return view;
        }

        return null;
    }

    /// <summary>
    /// Returns the HUD's view model, or null.
    /// </summary>
    private static InGameHudViewModel FindViewModel(KingArt.Ui.Public.MVVM.View view)
    {
        if (view == null)
            return null;

        return view.ViewModel?.TryCast<InGameHudViewModel>() ?? view.BindingTarget?.TryCast<InGameHudViewModel>();
    }

    /// <summary>
    /// Reads a part of the map. A failure is logged: the map goes on without it.
    /// </summary>
    private static void TryRead(string part, Action read)
    {
        try
        {
            read();
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Failed to read {part}: {exception}");
        }

        return;
    }

    /// <summary>
    /// Reads the image of the HUD's MiniMap/Map object: its sprite or texture, or its material's.
    /// </summary>
    private static void ReadImage(Graphic graphic, MapData map)
    {
        var sprite = graphic.TryCast<Image>()?.sprite;
        if (sprite != null && sprite.rect.width >= MinImageSize)
        {
            var rect = sprite.textureRect;
            map.Texture = sprite.texture;
            map.UVRect = new Rect(rect.x / map.Texture.width, rect.y / map.Texture.height, rect.width / map.Texture.width, rect.height / map.Texture.height);
            return;
        }

        var rawImage = graphic.TryCast<RawImage>();
        if (rawImage != null && rawImage.texture != null && rawImage.texture.width >= MinImageSize)
        {
            map.Texture = rawImage.texture;
            map.UVRect = rawImage.uvRect;
            return;
        }

        foreach (var propertyName in graphic.material.GetTexturePropertyNames())
        {
            var texture = graphic.material.GetTexture(propertyName);
            if (texture == null || texture.width < MinImageSize)
                continue;

            map.Texture = texture;
            return;
        }

        throw new InvalidOperationException($"No image on the game's minimap: {graphic.GetIl2CppType().Name}, texture '{graphic.mainTexture?.name}', material '{graphic.material.name}'.");
    }

    /// <summary>
    /// Returns the graphic of the HUD's MiniMap/Map object.
    /// </summary>
    private static Graphic FindMapGraphic(Transform hud)
    {
        foreach (var graphic in hud.GetComponentsInChildren<Graphic>(true))
        {
            var transform = graphic.transform;
            if (transform.name == "Map" && transform.parent.name == "MiniMap")
                return graphic;
        }

        throw new InvalidOperationException("No minimap in the game's HUD.");
    }

    /// <summary>
    /// Reads the area units can go in, from the navigation of the environment: the map's own obstacles, without the players' buildings.
    /// </summary>
    private static void ReadPlayableArea(Rect area, MapData map)
    {
        var environment = GameMatchReader.Game.BattleView.NavigationSystemActor._navigationSystem._environment;
        map.Perimeter = Normalize(environment.Perimeter, area);

        var navigation = environment.GetCollisionModel(NavMeshType.Environment);
        var perimeterShape = navigation._perimeterShape;
        foreach (var pair in navigation._shapeMeshIds)
        {
            var shape = pair.Key;
            if (perimeterShape == null || shape.Pointer != perimeterShape.Pointer)
                map.Obstacles.Add(Normalize(navigation.ToVertices2D(shape), area));
        }

        Plugin.Logger.LogInfo($"Playable area: {map.Perimeter.Count} corners, {map.Obstacles.Count} obstacles.");

        return;
    }

    /// <summary>
    /// Reads where the players start: at their headquarters, or else where their cameras start.
    /// </summary>
    private static void ReadStartPoints(MiniMapModuleViewModel minimap, Rect area, MapData map)
    {
        foreach (var slot in GameMatchReader.Game.ScenarioConfig.BattleSlotsConfig.GetPlayableBattleSlotConfigs())
        {
            var headquarters = FindHeadquarters(minimap, slot.BattleSlotId);
            map.StartPoints.Add(new StartPoint
            {
                SlotId = (int)slot.BattleSlotId,
                Position = Normalize(headquarters ?? ToWorld(slot.CameraStartPosition), area),
            });
            Plugin.Logger.LogInfo($"  Start of slot {slot.BattleSlotId}: headquarters at {headquarters?.ToString() ?? "(none)"}, camera at {ToWorld(slot.CameraStartPosition)}.");
        }

        return;
    }

    /// <summary>
    /// Returns the position of the slot's first headquarters, or null.
    /// </summary>
    private static Vector2? FindHeadquarters(MiniMapModuleViewModel minimap, BattleSlotId slotId)
    {
        var game = GameMatchReader.Game;
        var entities = game.BattleView.EntitySystemActor;
        foreach (var pair in entities._entityIdToActorId)
        {
            var entity = entities.GetEntityInfoActor(pair.Value);
            if (entity.Type != EntityType.Structure || entity.BattleSlotId != slotId || !game._structureSystem.IsHeadquarters(pair.Key))
                continue;

            if (minimap.SpatialService.TryGetPosition2D(pair.Key, out var position))
                return position;
        }

        return null;
    }

    /// <summary>
    /// Reads the points of the indicators.
    /// </summary>
    private static void ReadPoints(
        MiniMapModuleViewModel minimap,
        Il2CppSystem.Collections.ObjectModel.ObservableCollection<MiniMapIndicatorBaseViewModel> indicators,
        Rect area,
        MapData map,
        HashSet<int> readEntities)
    {
        for (var i = 0; i < indicators.Count; i++)
        {
            var indicator = indicators[i];
            var entityId = indicator.EntityId;
            if (!readEntities.Add(entityId) || !minimap.SpatialService.TryGetPosition2D(entityId, out var position))
                continue;

            var identifier = minimap.EntityService.GetEntityIdentifier(entityId);
            var type = GetPointType($"{identifier} {indicator.MapIcon}");
            Plugin.Logger.LogInfo($"  Point '{identifier}', icon '{indicator.MapIcon}', at {position}: {type?.ToString() ?? "unknown, not shown"}.");
            if (type == null)
                continue;

            map.StrategicPoints.Add(new StrategicPoint
            {
                EntityId = entityId,
                Type = type.Value,
                Position = Normalize(position, area),
            });
        }

        return;
    }

    /// <summary>
    /// Returns the kind of a point by the game's names of it, or null.
    /// </summary>
    private static PointType? GetPointType(string names)
    {
        names = names.ToLowerInvariant();
        if (names.Contains("victory") || names.Contains("flag") || names.Contains("domination"))
            return PointType.VictoryPoint;
        if (names.Contains("power") || names.Contains("generator"))
            return PointType.Power;
        if (names.Contains("requisition") || names.Contains("listening"))
            return PointType.Requisition;

        return null;
    }

    /// <summary>
    /// Converts a position of the game's simulation to the world: its y goes the other way.
    /// </summary>
    private static Vector2 ToWorld(Vector2D position) => new Vector2(position.X, -position.Y);

    /// <summary>
    /// Converts a polygon of the game's simulation to the minimap's positions.
    /// </summary>
    private static List<Vector2> Normalize(Il2CppStructArray<Vector2D> polygon, Rect area)
        => polygon.Select(corner => Normalize(ToWorld(corner), area)).ToList();

    /// <summary>
    /// Converts a position in the world to the minimap's (see MapData).
    /// </summary>
    public static Vector2 Normalize(Vector2 position, Rect area)
        => new Vector2((position.x - area.xMin) / area.width, (area.yMax - position.y) / area.height);
}
