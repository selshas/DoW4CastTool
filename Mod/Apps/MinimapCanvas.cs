using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DoW4CastTool.Mod;

/// <summary>
/// The canvas over the minimap of the match's map: its image turned as the game's minimap, and its points kept heading up over it.
/// </summary>
public class MinimapCanvas : DrawableCanvas
{
    private const string PointPrefabFolder = "Assets/Resources/Prefabs/IngameOverlay/MinimapCanvas";
    private const float VeilAlpha = 0.25f;
    private const float RefreshInterval = 0.1f; // Seconds between the readings of the game's present state.

    private static readonly Color FreeStartPointColor = new Color32(0x33, 0x33, 0x33, 0xFF); // No player there: dark grey.

    public RawImage RawImg_MinimapCanvas_Background;

    // The containers of the points on the drawable area.
    public RectTransform StartPointsRoot;
    public RectTransform RequisitionsRoot;
    public RectTransform PowersRoot;
    public RectTransform VictoryPointsRoot;

    public MinimapCanvasFilter Filter;

    private MapData map; // Null without one.
    private float nextRefresh;

    private MinimapBackground background;
    private MinimapCanvasEntities entities;
    private readonly List<RectTransform> points = new List<RectTransform>(); // Every marker of the map itself: turned back upright.
    private readonly List<MinimapCanvasStartPoint> startPoints = new List<MinimapCanvasStartPoint>();
    private readonly List<MinimapCanvasPoint> strategicPoints = new List<MinimapCanvasPoint>(); // Of the map's strategic points, in their order.

    /// <summary>
    /// Follows the filter and the match's map.
    /// </summary>
    public override void Initialize()
    {
        base.Initialize();

        RawImg_MinimapCanvas_Background.raycastTarget = true; // Covers the game's UI behind it (see InputGate.DrawSurface).
        CreateVeil();
        StopPixelSnapping(StartPointsRoot.parent);
        background = new MinimapBackground(RawImg_MinimapCanvas_Background);
        entities = new MinimapCanvasEntities(Transform_TargetCanvas, StartPointsRoot.parent);
        Filter.Connect(this);
        Transform.Find("Root/ClearButton").gameObject.AddComponent<ClickHandler>().Clicked = Clear;
        MatchDataManager.MatchDataChanged += ShowGameMode;
        MatchDataManager.PlayerColorsChanged += _ => ShowStartPointColors();
        MatchDataManager.MapDataChanged += ShowMap;
        ShowGameMode(null);
        ShowMap(null);

        return;
    }

    /// <summary>
    /// Follows the rotation of the game's minimap, and shows the game's present state now and then.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (map == null)
            return;

        SetRotation(ReadRotation());
        if (Time.unscaledTime >= nextRefresh)
            ShowLiveState();

        return;
    }

    /// <summary>
    /// Creates the black veil darkening the game behind the canvas, over the whole screen. It is behind the other apps, and lets clicks through.
    /// </summary>
    private void CreateVeil()
    {
        Transform.SetAsFirstSibling();

        var veil = new GameObject("Veil").AddComponent<Image>();
        veil.color = new Color(0.0f, 0.0f, 0.0f, VeilAlpha);
        veil.raycastTarget = false;

        var rectTransform = veil.rectTransform;
        rectTransform.SetParent(Transform, false);
        rectTransform.SetAsFirstSibling();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        return;
    }

    /// <summary>
    /// Stops snapping what is under the object to the screen's pixels, which moves each image by itself: a ring off its icon's centre.
    /// </summary>
    private static void StopPixelSnapping(Transform target)
    {
        var canvas = target.gameObject.AddComponent<Canvas>();
        canvas.overridePixelPerfect = true;
        canvas.pixelPerfect = false;

        return;
    }

    /// <summary>
    /// Shows the filter's toggles of the match's game mode.
    /// </summary>
    private void ShowGameMode(MatchData matchData) => Filter.SetGameMode(matchData?.GameMode);

    /// <summary>
    /// Shows the map: its image, and its points. Null (no match, or an unknown map): the placeholder image.
    /// </summary>
    private void ShowMap(MapData mapData)
    {
        points.ForEach(point => Object.Destroy(point.gameObject));
        points.Clear();
        strategicPoints.Clear();
        startPoints.Clear();

        map = mapData;
        background.Show(mapData);
        if (mapData != null)
            PlacePoints(mapData);

        SetRotation((map != null) ? ReadRotation() : 0.0f);
        ShowLiveState();

        return;
    }

    /// <summary>
    /// Shows the players' units and buildings, and the points' states. None without a map.
    /// </summary>
    private void ShowLiveState()
    {
        nextRefresh = Time.unscaledTime + RefreshInterval;

        var state = (map != null)
            ? MatchDataManager.Try("read the units, the buildings and the points", () => GameEntityReader.Read(map))
            : null;

        entities.Show(state?.Entities ?? new List<MapEntity>());
        for (var i = 0; i < strategicPoints.Count; i++)
            strategicPoints[i].Show(state?.Points[i] ?? new PointState());

        return;
    }

    /// <summary>
    /// Reads the rotation of the game's minimap.
    /// </summary>
    private static float ReadRotation() => MatchDataManager.Try("read the minimap's rotation", GameMapReader.ReadRotation);

    /// <summary>
    /// Places the map's points over the minimap. The start points are lettered A, B, C... and filled by the colour of the player on each.
    /// </summary>
    private void PlacePoints(MapData mapData)
    {
        foreach (var strategicPoint in mapData.StrategicPoints)
        {
            var (prefabName, root) = strategicPoint.Type switch
            {
                PointType.Requisition => ("StrategyPoint_Requisition", RequisitionsRoot),
                PointType.Power => ("StrategyPoint_Power", PowersRoot),
                _ => ("StrategyPoint_VictoryPoint", VictoryPointsRoot),
            };
            var prefab = ModAssets.Load<GameObject>($"{PointPrefabFolder}/{prefabName}.prefab");
            var marker = Object.Instantiate(prefab, root, false);
            PlacePoint(marker, strategicPoint.Position);
            strategicPoints.Add(new MinimapCanvasPoint(marker, strategicPoint));
        }

        for (var index = 0; index < mapData.StartPoints.Count; index++)
        {
            var startPoint = mapData.StartPoints[index];
            var marker = UIBinder.Create("StartPoint", StartPointsRoot).Get<MinimapCanvasStartPoint>();
            startPoints.Add(marker);
            PlacePoint(marker.GameObject, startPoint.Position);
        }
        ShowStartPointColors();

        return;
    }

    /// <summary>
    /// Letters the start points, and fills them by the present colours of their players.
    /// </summary>
    private void ShowStartPointColors()
    {
        for (var index = 0; index < startPoints.Count; index++)
            startPoints[index].SetData(MinimapMarkers.GetPlayerColor(map.StartPoints[index].SlotId) ?? FreeStartPointColor, index);

        return;
    }

    /// <summary>
    /// Places the point at its position on the minimap.
    /// </summary>
    private void PlacePoint(GameObject point, Vector2 position)
    {
        var rectTransform = point.GetComponent<RectTransform>();
        MinimapMarkers.Place(rectTransform, position, Transform_TargetCanvas);
        point.SetActive(true);
        points.Add(rectTransform);

        return;
    }

    /// <summary>
    /// Turns the minimap with its strokes to the angle, clockwise, the points turning back by it.
    /// </summary>
    private void SetRotation(float degrees)
    {
        Transform_TargetCanvas.localRotation = Quaternion.Euler(0.0f, 0.0f, -degrees); // Unity's z turns counter-clockwise.

        var uprightRotation = Quaternion.Euler(0.0f, 0.0f, degrees);
        points.ForEach(point => point.localRotation = uprightRotation);
        entities.SetRotation(uprightRotation);

        return;
    }
}
