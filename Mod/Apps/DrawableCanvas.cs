using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// A canvas to draw on over the game: the left button draws, the right button erases.
/// </summary>
public abstract class DrawableCanvas : UtilityAppBase
{
    // In reference resolution pixels: scaled by the UI's scale factor, like the emulated cursor.
    private const float PenRadius = 4.0f;
    private const float EraserRadius = 32.0f;

    private const int PenColorKeyCount = 6; // Keys 1 ~ 6 pick the pen colours.

    public Helper Helper;

    public RectTransform Transform_TargetCanvas;
    public RectTransform ChunksRoot;
    public RawImage RawImage_EmulatedCursor;

    public Material Mat_DrawSpot;
    public Material Mat_EraseSpot;

    public InputGate InputGate { get; set; }

    private Canvas rootCanvas;
    private ChunkedCanvas chunkedCanvas;

    private Vector2 cursorPos_prev;

    private Color penColor;
    private int penColorIndex; // Of the pen colours.

    /// <summary>
    /// Makes the chunks' container cover the drawable area, and follows the match.
    /// </summary>
    public override void Initialize()
    {
        rootCanvas = Transform.GetComponentInParent<Canvas>(true);

        ChunksRoot.anchorMin = Vector2.zero;
        ChunksRoot.anchorMax = Vector2.one;
        ChunksRoot.offsetMin = Vector2.zero;
        ChunksRoot.offsetMax = Vector2.zero;

        LoadMatch(MatchDataManager.MatchData);
        MatchDataManager.MatchDataChanged += LoadMatch;
        MatchDataManager.PlayerColorsChanged += _ => SelectPenColor(penColorIndex);

        return;
    }

    /// <summary>
    /// Starts from the current cursor, so no line comes from where it was when the canvas was hidden.
    /// </summary>
    public override void OnActivated() => cursorPos_prev = Mouse.current.position.ReadValue();

    /// <summary>
    /// Clears the canvas to transparent.
    /// </summary>
    public void Clear() => chunkedCanvas?.Clear();

    /// <summary>
    /// Moves the cursor ring, draws or erases from the previous frame's cursor to this frame's, and handles the keys.
    /// </summary>
    public override void Update()
    {
        FitToDrawableArea();

        var mouse = Mouse.current;
        var cursorPos = mouse.position.ReadValue();

        RawImage_EmulatedCursor.transform.position = cursorPos;
        RawImage_EmulatedCursor.gameObject.SetActive(IsInsideCanvas(cursorPos));

        if (mouse.leftButton.isPressed && InputGate.AllowsDrawing)
            DrawLine(cursorPos_prev, cursorPos, PenRadius, Mat_DrawSpot, penColor);
        else if (mouse.rightButton.isPressed && InputGate.AllowsErasing)
            DrawLine(cursorPos_prev, cursorPos, EraserRadius, Mat_EraseSpot, Color.clear);

        cursorPos_prev = cursorPos;

        if (!ConfigWindow.IsTyping)
            HandleKeys(Keyboard.current);

        return;
    }

    /// <summary>
    /// The pen's palette: the colours of the match's players, the teams taking turns (T1P1, T2P1, T1P2, T2P2...). Each colour once, at most
    /// one per pen colour key. Empty without a match.
    /// </summary>
    public static List<Color> GetPenColors()
    {
        var colors = new List<Color>();
        if (!MatchDataManager.HasMatch)
            return colors;

        var teams = MatchDataManager.MatchData.Teams;
        var turnCount = teams.Max(team => team.Players.Count);
        for (var turn = 0; turn < turnCount; turn++)
        {
            foreach (var team in teams.Where(team => turn < team.Players.Count))
                colors.Add(team.Players[turn].Color);
        }

        return colors
            .Distinct()
            .Take(PenColorKeyCount)
            .ToList();
    }

    /// <summary>
    /// Handles the keys: the pen colours, and clearing.
    /// </summary>
    private void HandleKeys(Keyboard keyboard)
    {
        if (keyboard.deleteKey.wasPressedThisFrame)
            Clear();

        if (keyboard.digit1Key.wasPressedThisFrame)
            SelectPenColor(0);
        if (keyboard.digit2Key.wasPressedThisFrame)
            SelectPenColor(1);
        if (keyboard.digit3Key.wasPressedThisFrame)
            SelectPenColor(2);
        if (keyboard.digit4Key.wasPressedThisFrame)
            SelectPenColor(3);
        if (keyboard.digit5Key.wasPressedThisFrame)
            SelectPenColor(4);
        if (keyboard.digit6Key.wasPressedThisFrame)
            SelectPenColor(5);

        return;
    }

    /// <summary>
    /// Picks the pen colour of the index (key 1 is 0). Nothing when the match has fewer colours.
    /// </summary>
    private void SelectPenColor(int index)
    {
        var penColors = GetPenColors();
        if (index >= penColors.Count)
            return;

        penColorIndex = index;
        SetPenColor(penColors[index]);

        return;
    }

    /// <summary>
    /// Sets the pen's colour, and the cursor ring's.
    /// </summary>
    private void SetPenColor(Color color)
    {
        penColor = color;
        RawImage_EmulatedCursor.color = color;

        return;
    }

    /// <summary>
    /// Starts the new match: clears the previous one's drawings, and takes the first colour of the new palette.
    /// </summary>
    private void LoadMatch(MatchData matchData)
    {
        Clear();
        SetPenColor(Color.white); // Without a match there are no player colours.
        SelectPenColor(0);

        return;
    }

    /// <summary>
    /// Makes the canvas of the drawable area's size in screen pixels, blank. Again when that changes (e.g. the game's resolution).
    /// </summary>
    private void FitToDrawableArea()
    {
        var areaSize = Vector2.Scale(Transform_TargetCanvas.rect.size, Transform_TargetCanvas.lossyScale);
        var width = Mathf.RoundToInt(areaSize.x);
        var height = Mathf.RoundToInt(areaSize.y);
        if ((chunkedCanvas != null) && ((width == chunkedCanvas.CanvasWidth) && (height == chunkedCanvas.CanvasHeight)))
            return;

        chunkedCanvas?.Release();
        chunkedCanvas = new ChunkedCanvas(width, height, ChunksRoot);

        return;
    }

    /// <summary>
    /// Draws spots of the material along the line of screen positions, close enough to look continuous.
    /// Nothing without a battle.
    /// </summary>
    private void DrawLine(Vector2 from, Vector2 to, float radius, Material material, Color color)
    {
        if (!MatchDataManager.IsBattleRunning)
            return;

        var scaledRadius = radius * rootCanvas.scaleFactor;
        var stepCount = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / scaledRadius));

        for (var step = 1; step <= stepCount; step++)
        {
            var screenPos = Vector2.Lerp(from, to, (float)step / stepCount);
            chunkedCanvas.BlitSpot(ToCanvasPosition(screenPos), scaledRadius, material, color);
        }

        return;
    }

    /// <summary>
    /// Returns whether the screen position is on the drawable area.
    /// </summary>
    private bool IsInsideCanvas(Vector2 screenPos)
    {
        var canvasPos = ToCanvasPosition(screenPos);

        return ((0.0f <= canvasPos.x) && (canvasPos.x <= chunkedCanvas.CanvasWidth))
            && ((0.0f <= canvasPos.y) && (canvasPos.y <= chunkedCanvas.CanvasHeight));
    }

    /// <summary>
    /// Converts a screen position to the drawable area's canvas pixels, from its lower-left corner, whatever the area's rotation.
    /// </summary>
    private Vector2 ToCanvasPosition(Vector2 screenPos)
    {
        var pivot_screen = (Vector2)Transform_TargetCanvas.position; // Screen space overlay: world positions are screen pixels.
        var unrotatedPos = (Vector2)(Quaternion.Inverse(Transform_TargetCanvas.rotation) * (screenPos - pivot_screen));
        var pivot_canvas = Vector2.Scale(Transform_TargetCanvas.pivot, new Vector2(chunkedCanvas.CanvasWidth, chunkedCanvas.CanvasHeight));

        return unrotatedPos + pivot_canvas;
    }
}
