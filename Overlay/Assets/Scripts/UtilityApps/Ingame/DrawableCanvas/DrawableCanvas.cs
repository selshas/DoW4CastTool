using SharpHook.Data;

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using UnityEngine.UI;

using static GlobalInputSystem;
using DeviceType = GlobalInputSystem.DeviceType;
using KeyCode = SharpHook.Data.KeyCode;

public abstract partial class DrawableCanvas : UtilityAppBase
{
    public Helper Helper;

    public RawImage RawImg_TargetCanvas = null;
    public Transform Transform_TargetCanvas;
    protected RectTransform rectTransform_targetCanvas;

    protected Vector2 cursorPos_curr;
    protected Vector2 cursorPos_prev;

    protected Transform transform_emulatedCursor;
    public RawImage RawImage_EmulatedCursor;

    public ChunkedCanvas Canvas => chunkedCanvas;
    protected ChunkedCanvas chunkedCanvas;
    public RectTransform ChunksRoot; // The canvas's chunks' container: the drawable area's Chunks, made to cover it (see Start).

    public Material Mat_DrawSpot;
    public Material Mat_EraseSpot;

    // In reference resolution pixels: scaled by the UI's scale factor, like the emulated cursor (see DrawSpot, EraseSpot).
    private const float DRAW_RADIUS = 4f;
    private const float ERASE_RADIUS = 32f;
    private Canvas rootCanvas; // Its scale factor (the CanvasScaler's) turns the radii into screen pixels.

    private const int PenColorKeyCount = 6; // Keys 1 ~ 6 pick the pen colours (see InitializeInputs).

    public Color CurrentPenColor
    {
        get => currentPenColor;
        set
        {
            currentPenColor = value;
            RawImage_EmulatedCursor.color = value;
        }
    }
    protected Color currentPenColor;

    protected virtual void Awake()
    {
        // Through the property, which tints the cursor ring too: a canvas first activated after a match arrived (e.g. the minimap's
        // first F2) starts with the palette's first colour, its ring included.
        var penColors = GetPenColors();
        CurrentPenColor = (penColors.Count > 0)
            ? (Color)penColors[0].Color
            : Color.white; // No match yet: no player colours to draw with.

        transform_emulatedCursor = RawImage_EmulatedCursor.transform;

        rectTransform_targetCanvas = Transform_TargetCanvas.GetComponent<RectTransform>();
        RawImg_TargetCanvas ??= Transform_TargetCanvas.GetComponent<RawImage>();

        rootCanvas = GetComponentInParent<Canvas>().rootCanvas;

        MatchDataManager.MatchDataChanged += LoadMatch;

        return;
    }

    protected override void Start()
    {
        base.Start();

        cursorPos_prev = cursorPos_curr = ApplicationSetup.GetCursorViewportPosition();

        Mat_DrawSpot.SetVector("_Color", CurrentPenColor);

        // The chunks are anchored as fractions of their container, and the pen and eraser map onto the drawable area (see
        // ToCanvasPosition): the container must cover the drawable area exactly.
        if (ChunksRoot == null)
            throw new MissingReferenceException($"[{nameof(DrawableCanvas)}] No chunks container assigned on '{name}'.");

        ChunksRoot.anchorMin = Vector2.zero;
        ChunksRoot.anchorMax = Vector2.one;
        ChunksRoot.offsetMin = Vector2.zero;
        ChunksRoot.offsetMax = Vector2.zero;

        // The drawable area's own size in screen pixels (its rect times its scale), whatever its size in the scene and its rotation.
        var areaSize = Vector2.Scale(rectTransform_targetCanvas.rect.size, rectTransform_targetCanvas.lossyScale);
        chunkedCanvas = new ChunkedCanvas(Mathf.RoundToInt(areaSize.x), Mathf.RoundToInt(areaSize.y), ChunksRoot);
        //RawImg_TargetCanvas.enabled = false;

        return;
    }

    /// <summary>
    /// Returns whether the cursor is on the drawable area, rotated or not: its canvas position (see ToCanvasPosition) is inside the canvas.
    /// </summary>
    protected bool IsCursorInsideCanvas()
    {
        var canvasPos = ToCanvasPosition(cursorPos_curr);

        return ((0.0f <= canvasPos.x) && (canvasPos.x <= chunkedCanvas.CanvasWidth))
            && ((0.0f <= canvasPos.y) && (canvasPos.y <= chunkedCanvas.CanvasHeight));
    }

    /// <summary>
    /// Converts a screen position to the drawable area's canvas pixels, from its lower-left corner, whatever the area's rotation
    /// (e.g. MinimapCanvas rotates it, mid-animation too): the position relative to the area's pivot, turned by the inverse of the area's
    /// rotation on screen, plus the pivot's place in the canvas.
    /// </summary>
    protected Vector2 ToCanvasPosition(Vector2 screenPos)
    {
        var pivot_screen = RectTransformUtility.WorldToScreenPoint(null, rectTransform_targetCanvas.position);
        var unrotatedPos = (Vector2)(Quaternion.Inverse(rectTransform_targetCanvas.rotation) * (screenPos - pivot_screen));
        var pivot_canvas = Vector2.Scale(rectTransform_targetCanvas.pivot, new Vector2(chunkedCanvas.CanvasWidth, chunkedCanvas.CanvasHeight));

        return unrotatedPos + pivot_canvas;
    }

    /// <summary>
    /// Reads this frame's cursor before the input commands run (base.Update), so a stroke reaches the cursor in the same frame.
    /// </summary>
    protected override void Update()
    {
        cursorPos_prev = cursorPos_curr;
        cursorPos_curr = ApplicationSetup.GetCursorViewportPosition();
        transform_emulatedCursor.position = cursorPos_curr;

        transform_emulatedCursor.gameObject.SetActive(IsCursorInsideCanvas());

        base.Update();

        return;
    }

    protected override void OnDestroy()
    {
        MatchDataManager.MatchDataChanged -= LoadMatch;
        chunkedCanvas?.Release();

        base.OnDestroy();

        return;
    }

    /// <summary>
    /// The pen's palette: the colours of the match's players, the teams taking turns: each team's first player, then each team's
    /// second player, and so on (T1P1, T2P1, T3P1, T1P2, T2P2...). Each colour once, at most one per pen colour key (1 ~ 6).
    /// Empty without a match. A player colour not in the palette throws (see PaletteDataLoader.GetColor).
    /// </summary>
    public List<PaletteColor> GetPenColors()
    {
        var penColors = new List<PaletteColor>();
        var matchData = MatchDataManager.Instance.MatchData;
        if (matchData == null)
            return penColors;

        // Each team's players in slot order; an empty slot is -1.
        var teamPlayers = matchData.Teams
            .Select(team => team.PlayerIndices
                .Where(playerIndex => playerIndex != -1)
                .Select(playerIndex => matchData.Players[playerIndex])
                .Where(player => player != null)
                .ToList())
            .ToList();
        var turnCount = teamPlayers
            .Select(players => players.Count)
            .DefaultIfEmpty(0)
            .Max();

        for (var turn = 0; turn < turnCount; turn++)
        {
            foreach (var players in teamPlayers)
            {
                if (turn >= players.Count)
                    continue;

                var color = PaletteDataLoader.GetColor(players[turn].Color);
                if (penColors.All(penColor => penColor.Key != color.Key))
                    penColors.Add(color);
            }
        }

        return penColors
            .Take(PenColorKeyCount)
            .ToList();
    }

    /// <summary>
    /// Picks the pen colour of the index (key 1 is 0). Nothing when the match has fewer colours.
    /// </summary>
    private void SelectPenColor(int index)
    {
        var penColors = GetPenColors();
        if (index < penColors.Count)
            CurrentPenColor = penColors[index].Color;

        return;
    }


    public void Clear()
    {
        chunkedCanvas?.Clear();

        return;
    }

    /// <summary>
    /// Starts the new match: clears the previous match's drawings, and takes the first colour of the new palette (see GetPenColors).
    /// </summary>
    private void LoadMatch(MatchData matchData)
    {
        Clear();
        SelectPenColor(0);

        return;
    }

    /// <summary>
    /// Returns whether another UI element is under the cursor. The drawable area and its chunks are not raycast targets (the overlay
    /// stays click-through over them, see ApplicationSetup), so any raycast hit is a UI element over the canvas.
    /// </summary>
    protected bool IsCursorOverOtherUI()
        => UIRaycastTracker.Instance.ResultCount > 0;

    /// <summary>
    /// Draws a pen spot at the screen position, on the drawable area as it is rotated (see ToCanvasPosition).
    /// Nothing without a match, or while the cursor is over another UI element.
    /// </summary>
    public void DrawSpot(Vector2 pos)
    {
        if (!MatchDataManager.Instance.HasMatch || IsCursorOverOtherUI())
            return;

        var canvasPos = ToCanvasPosition(pos);

        Mat_DrawSpot.SetVector("_Color", CurrentPenColor);

        chunkedCanvas.BlitSpot(canvasPos, DRAW_RADIUS * rootCanvas.scaleFactor, Mat_DrawSpot);

        return;
    }

    /// <summary>
    /// Erases a spot at the screen position, on the drawable area as it is rotated (see ToCanvasPosition).
    /// Nothing without a match, or while the cursor is over another UI element.
    /// </summary>
    public void EraseSpot(Vector2 pos)
    {
        if (!MatchDataManager.Instance.HasMatch || IsCursorOverOtherUI())
            return;

        var canvasPos = ToCanvasPosition(pos);

        chunkedCanvas.BlitSpot(canvasPos, ERASE_RADIUS * rootCanvas.scaleFactor, Mat_EraseSpot);

        return;
    }

    public override void InitializeInputs()
    {
        AddInputCmd(
            DeviceType.Mouse, (uint)MouseButton.Button1,
            InputState.Pressed,
            (self) =>
            {
                DrawSpot(cursorPos_curr);
            }
        );
        AddInputCmd(
            DeviceType.Mouse, (uint)MouseButton.Button1,
            InputState.Hold,
            (self) =>
            {
                Vector2 cursorPos_delta = (cursorPos_curr - cursorPos_prev);

                int steps = Mathf.RoundToInt(cursorPos_delta.magnitude / 4.0f);
                float dt = 1.0f / steps;

                for (float t = 0; t <= 1.0f; t += dt)
                    DrawSpot(cursorPos_delta * t + cursorPos_prev);
            }
        );

        AddInputCmd(
            DeviceType.Mouse, (uint)MouseButton.Button2,
            InputState.Pressed,
            (self) =>
            {
                Vector2 cursorPos_delta = (cursorPos_curr - cursorPos_prev);

                int steps = Mathf.RoundToInt(cursorPos_delta.magnitude / 4.0f);
                float dt = 1.0f / steps;

                for (float t = 0; t <= 1.0f; t += dt)
                    EraseSpot(cursorPos_delta * t + cursorPos_prev);
            }
        );
        AddInputCmd(
            DeviceType.Mouse, (uint)MouseButton.Button2,
            InputState.Hold,
            (self) =>
            {
                EraseSpot(cursorPos_curr);
            }
        );

        AddInputCmd(
            DeviceType.Mouse, (uint)MouseButton.Button3,
            InputState.Pressed,
            (self) =>
            {
                Clear();
            }
        );

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcTab,
            InputState.Pressed,
            (self) =>
            {
                var controller = IngameAppController.Instance;
                if (controller.GetApp<ScreenCanvas>().gameObject.activeSelf)
                    controller.SetAppActive<MinimapCanvas>(true);
                else
                    controller.SetAppActive<ScreenCanvas>(true);
            }
        );

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcF7,
            InputState.Pressed,
            (self) =>
            {
                ToggleHelper();
            }
        );

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.Vc1,
            InputState.Pressed,
            (self) =>
            {
                SelectPenColor(0);
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.Vc2,
            InputState.Pressed,
            (self) =>
            {
                SelectPenColor(1);
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.Vc3,
            InputState.Pressed,
            (self) =>
            {
                SelectPenColor(2);
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.Vc4,
            InputState.Pressed,
            (self) =>
            {
                SelectPenColor(3);
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.Vc5,
            InputState.Pressed,
            (self) =>
            {
                SelectPenColor(4);
            }
        );
        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.Vc6,
            InputState.Pressed,
            (self) =>
            {
                SelectPenColor(5);
            }
        );

        return;
    }

    protected void ToggleHelper()
    {
        Helper.gameObject.SetActive(!Helper.gameObject.activeSelf);

        return;
    }

} // end of class