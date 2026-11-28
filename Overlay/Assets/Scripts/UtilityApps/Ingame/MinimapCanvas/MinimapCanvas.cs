using System.Collections;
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
    /// Loads the map data of the map name from the content, and shows its minimap.
    /// No map name (e.g. no match: the no data state): the placeholder minimap. A map not in the content: the placeholder, reported.
    /// </summary>
    public void LoadMapData(string mapName)
    {
        MapData = null;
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

        return;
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