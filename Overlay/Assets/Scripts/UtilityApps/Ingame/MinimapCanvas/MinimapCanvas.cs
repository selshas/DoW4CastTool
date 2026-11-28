using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static GlobalInputSystem;
using DeviceType = GlobalInputSystem.DeviceType;
using KeyCode = SharpHook.Data.KeyCode;
using Debug = UnityEngine.Debug;

public class MinimapCanvas : DrawableCanvas
{
    public RawImage RawImg_MinimapCanvas_Background;

    // The map shown, from the content (see LoadMapData); null without a map.
    public MapData MapData { get; private set; }

    // The point prefabs, in Resources. A prefab's size is in the minimap's pixels (see PlacePoint).
    private const string StartPointPrefabPath = "Prefabs/IngameOverlay/MinimapCanvas/StartPoint";
    private static readonly Dictionary<string, string> strategicPointPrefabPaths = new Dictionary<string, string>
    {
        { "requisition", "Prefabs/IngameOverlay/MinimapCanvas/StrategyPoint_Requisition" },
        { "power", "Prefabs/IngameOverlay/MinimapCanvas/StrategyPoint_Power" },
        { "victoryPoint", "Prefabs/IngameOverlay/MinimapCanvas/StrategyPoint_VictoryPoint" },
    };

    private static readonly Color FreeStartPointColor = new Color32(0x33, 0x33, 0x33, 0xFF); // No player there: dark grey.

    // The points' container on the drawable area, and a pool per prefab: a new map reuses the points instead of instantiating them.
    private RectTransform pointsRoot;
    private List<RectTransform> placedPoints = new List<RectTransform>(); // Kept heading up as the minimap turns (see KeepPointsUpright).
    private GameObjectPool startPointPool;
    private Dictionary<string, GameObjectPool> strategicPointPools;

    public float RotationDuration = 0.4f; // Seconds an animated rotation takes (see AnimateRotation).

    // The drawable area's rotation in degrees, clockwise, in [0, 360) (see SetRotation).
    public float Rotation { get; private set; }

    // Unwrapped angles, so an animation turns the way it was asked (e.g. 270 → 360, not back to 0) and quick steps add up.
    private float unwrappedRotation;
    private float rotationTarget; // Where the running animation ends; the rotation when idle.
    private Coroutine rotationAnimation;

    /// <summary>
    /// Loads the current match's map, and follows the match from then on: each match set loads its map, whether the canvas is
    /// active or not. (Awake runs on the canvas's first activation; a match set before that is loaded here.)
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        CreatePointsRoot();
        startPointPool = CreatePointPool(StartPointPrefabPath);
        strategicPointPools = new Dictionary<string, GameObjectPool>();
        foreach (var prefabPath in strategicPointPrefabPaths)
            strategicPointPools.Add(prefabPath.Key, CreatePointPool(prefabPath.Value));

        MatchDataManager.MatchDataChanged += LoadMatchMapData;
        LoadMatchMapData();

        return;
    }

    /// <summary>
    /// Stops following the match.
    /// </summary>
    protected override void OnDestroy()
    {
        MatchDataManager.MatchDataChanged -= LoadMatchMapData;

        base.OnDestroy();

        return;
    }

    /// <summary>
    /// Finishes a running rotation animation at once: its coroutine stops with the canvas.
    /// </summary>
    private void OnDisable()
    {
        if (rotationAnimation != null)
            SetRotation(rotationTarget);

        return;
    }

    /// <summary>
    /// Loads the map data of the map name from the content: shows its minimap, and places its points over it (see PlacePoints).
    /// No map name (e.g. no match: the no data state): the placeholder minimap, no points. A map not in the content: the same, reported.
    /// </summary>
    public void LoadMapData(string mapName)
    {
        MapData = null;
        ReleasePoints();
        if (string.IsNullOrEmpty(mapName))
        {
            RawImg_MinimapCanvas_Background.texture = MapDataLoader.NotFoundTexture;
            return;
        }

        if (!MapDataLoader.Maps.TryGetValue(mapName, out var mapData))
        {
            Debug.LogError($"[{nameof(MinimapCanvas)}] Map '{mapName}' is not in the content. Showing the placeholder minimap.");
            RawImg_MinimapCanvas_Background.texture = MapDataLoader.NotFoundTexture;

            return;
        }

        MapData = mapData;
        RawImg_MinimapCanvas_Background.texture = mapData.MinimapTexture;
        PlacePoints(mapData);

        return;
    }

    /// <summary>
    /// Places the map's points over the minimap: the strategic points by their type, then the start points above them, lettered
    /// A, B, C... and filled by the colour of the match's player on each (see GetStartPointColor). An unknown type is reported, skipped.
    /// </summary>
    private void PlacePoints(MapData mapData)
    {
        var pixelScale = pointsRoot.rect.width / mapData.MinimapTexture.width; // The minimap's pixels, on the drawable area.

        foreach (var strategicPoint in mapData.StrategicPoints)
        {
            if (!strategicPointPools.TryGetValue(strategicPoint.Type, out var pool))
            {
                Debug.LogError($"[{nameof(MinimapCanvas)}] Map '{mapData.Name}' has a strategic point of an unknown type '{strategicPoint.Type}'.");
                continue;
            }

            PlacePoint(pool, strategicPoint.Position, pixelScale);
        }

        for (var index = 0; index < mapData.StartPoints.Count; index++)
        {
            var startPoint = PlacePoint(startPointPool, mapData.StartPoints[index], pixelScale);
            startPoint.GetComponent<MinimapCanvasStartPoint>().SetData(GetStartPointColor(index), index);
        }

        return;
    }

    /// <summary>
    /// Takes a point from the pool onto the minimap, centred at its normalized position, at its prefab's size in the minimap's pixels,
    /// heading up whatever the minimap's rotation. Taken in order, so a later point is drawn above an earlier one.
    /// </summary>
    private GameObject PlacePoint(GameObjectPool pool, Vector2 position, float pixelScale)
    {
        var point = pool.Get(pointsRoot);
        var rectTransform = (RectTransform)point.transform;
        rectTransform.anchorMin = new Vector2(position.x, 1.0f - position.y); // The position's y goes down the minimap; anchors go up.
        rectTransform.anchorMax = rectTransform.anchorMin;
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.localRotation = Quaternion.Euler(0.0f, 0.0f, Rotation); // Undoes the minimap's turn (see KeepPointsUpright).
        rectTransform.localScale = Vector3.one * pixelScale;
        placedPoints.Add(rectTransform);

        return point;
    }

    /// <summary>
    /// Keeps the placed points heading up as the minimap turns: the drawable area turns by -Rotation, so each point turns back by it.
    /// </summary>
    private void KeepPointsUpright()
    {
        var uprightRotation = Quaternion.Euler(0.0f, 0.0f, Rotation);
        foreach (var point in placedPoints)
            point.localRotation = uprightRotation;

        return;
    }

    /// <summary>
    /// Returns the colour of the match's player on the start point (its index is MatchPlayer.StartPosition), or dark grey for none.
    /// </summary>
    private Color GetStartPointColor(int startPosition)
    {
        var matchDataManager = MatchDataManager.Instance;
        if (!matchDataManager.HasMatch)
            return FreeStartPointColor;

        var player = matchDataManager.MatchData.Players.Find(candidate => (candidate != null) && (candidate.StartPosition == startPosition));
        if (player == null)
            return FreeStartPointColor;

        return PaletteDataLoader.GetColor(player.Color).Color;
    }

    /// <summary>
    /// Returns every placed point to its pool.
    /// </summary>
    private void ReleasePoints()
    {
        placedPoints.Clear();
        startPointPool.ReleaseAll();
        foreach (var pool in strategicPointPools.Values)
            pool.ReleaseAll();

        return;
    }

    /// <summary>
    /// Creates the points' container on the drawable area, covering it: the points turn with the minimap. As its first child,
    /// it is below the strokes (ChunkedCanvas adds its chunks after it).
    /// </summary>
    private void CreatePointsRoot()
    {
        var root = new GameObject("MapPoints", typeof(RectTransform));
        root.layer = rectTransform_targetCanvas.gameObject.layer;

        pointsRoot = (RectTransform)root.transform;
        pointsRoot.SetParent(rectTransform_targetCanvas, false);
        pointsRoot.SetAsFirstSibling();
        pointsRoot.anchorMin = Vector2.zero;
        pointsRoot.anchorMax = Vector2.one;
        pointsRoot.offsetMin = Vector2.zero;
        pointsRoot.offsetMax = Vector2.zero;

        return;
    }

    /// <summary>
    /// Creates a pool of the prefab at the Resources path. A missing prefab throws: the overlay's resources are broken.
    /// </summary>
    private static GameObjectPool CreatePointPool(string prefabPath)
    {
        var prefab = Resources.Load<GameObject>(prefabPath);
        if (prefab == null)
            throw new MissingReferenceException($"[{nameof(MinimapCanvas)}] Point prefab not found: 'Resources/{prefabPath}'.");

        return GameObjectPool.Create(prefab.name, () => Instantiate(prefab));
    }

    /// <summary>
    /// Loads the map of the current match (see LoadMapData), or none without a match.
    /// </summary>
    private void LoadMatchMapData()
    {
        var matchDataManager = MatchDataManager.Instance;
        var mapName = (matchDataManager.HasMatch)
            ? matchDataManager.MatchData.MapName
            : null;
        LoadMapData(mapName);

        return;
    }

    /// <summary>
    /// Rotates the drawable area to the angle at once, in degrees clockwise. Any angle; kept in [0, 360) (e.g. -90 is 270, 450 is 90).
    /// Stops a running animation. The minimap and the strokes turn together; the pen and the eraser follow (see ToCanvasPosition).
    /// </summary>
    public void SetRotation(float degrees)
    {
        StopRotationAnimation();
        ApplyRotation(degrees);
        unwrappedRotation = Rotation;
        rotationTarget = Rotation;

        return;
    }

    /// <summary>
    /// Rotates the drawable area at once by the delta, in degrees clockwise (negative: counter-clockwise), from its current rotation.
    /// </summary>
    public void SetRotationBy(float delta) => SetRotation(Rotation + delta);

    /// <summary>
    /// Turns the drawable area to the angle with an ease-in-out over RotationDuration, the shorter way (e.g. from 270 to 0: +90).
    /// </summary>
    public void AnimateRotation(float degrees) => StartRotationAnimation(unwrappedRotation + Mathf.DeltaAngle(Rotation, degrees));

    /// <summary>
    /// Turns the drawable area by the delta with an ease-in-out over RotationDuration, in degrees clockwise (negative: counter-clockwise).
    /// During a running animation it goes on from that animation's target, so quick steps add up (e.g. two 90 steps: 180).
    /// </summary>
    public void AnimateRotationBy(float delta) => StartRotationAnimation(rotationTarget + delta);

    /// <summary>
    /// Starts easing from the current angle to the target (unwrapped), replacing a running animation.
    /// </summary>
    private void StartRotationAnimation(float target)
    {
        StopRotationAnimation();
        rotationTarget = target;
        rotationAnimation = StartCoroutine(AnimateRotationTo(unwrappedRotation, target));

        return;
    }

    /// <summary>
    /// Eases the rotation from one angle to another (unwrapped) over RotationDuration, ease-in-out, then settles within [0, 360).
    /// </summary>
    private IEnumerator AnimateRotationTo(float from, float to)
    {
        for (var elapsed = 0.0f; elapsed < RotationDuration; elapsed += Time.deltaTime)
        {
            ApplyRotation(Mathf.SmoothStep(from, to, elapsed / RotationDuration));
            yield return null;
        }

        rotationAnimation = null;
        SetRotation(to);

        yield break;
    }

    /// <summary>
    /// Stops the running rotation animation, if any, where it is.
    /// </summary>
    private void StopRotationAnimation()
    {
        if (rotationAnimation == null)
            return;

        StopCoroutine(rotationAnimation);
        rotationAnimation = null;

        return;
    }

    /// <summary>
    /// Turns the drawable area to the angle (degrees clockwise, unwrapped), keeping Rotation within [0, 360).
    /// </summary>
    private void ApplyRotation(float degrees)
    {
        unwrappedRotation = degrees;
        Rotation = Mathf.Repeat(degrees, 360.0f);
        rectTransform_targetCanvas.localRotation = Quaternion.Euler(0.0f, 0.0f, -Rotation); // Unity's z turns counter-clockwise.
        KeepPointsUpright();

        return;
    }


    public override void InitializeInputs()
    {
        base.InitializeInputs();

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcTab,
            InputState.Pressed,
            (self) => IngameAppController.Instance.SetAppActive<ScreenCanvas>(true)
        );

        return;
    }

} // end of class