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

    private static readonly Color PenColor = Color.red; // Until the matches and their player colours arrive (Step 3).

    public RectTransform Transform_TargetCanvas;
    public RectTransform ChunksRoot;
    public RawImage RawImage_EmulatedCursor;

    public Material Mat_DrawSpot;
    public Material Mat_EraseSpot;

    public InputGate InputGate { get; set; }

    private Canvas rootCanvas;
    private ChunkedCanvas chunkedCanvas;

    private Vector2 cursorPos_prev;

    /// <summary>
    /// Makes the chunks' container cover the drawable area, and the cursor ring the pen's colour.
    /// </summary>
    public override void Initialize()
    {
        rootCanvas = Transform.GetComponentInParent<Canvas>(true);

        ChunksRoot.anchorMin = Vector2.zero;
        ChunksRoot.anchorMax = Vector2.one;
        ChunksRoot.offsetMin = Vector2.zero;
        ChunksRoot.offsetMax = Vector2.zero;

        RawImage_EmulatedCursor.color = PenColor;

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
    /// Moves the cursor ring, and draws or erases from the previous frame's cursor to this frame's.
    /// </summary>
    public override void Update()
    {
        FitToDrawableArea();

        var mouse = Mouse.current;
        var cursorPos = mouse.position.ReadValue();

        RawImage_EmulatedCursor.transform.position = cursorPos;
        RawImage_EmulatedCursor.gameObject.SetActive(IsInsideCanvas(cursorPos));

        if (mouse.leftButton.isPressed)
            DrawLine(cursorPos_prev, cursorPos, PenRadius, Mat_DrawSpot, PenColor);
        else if (mouse.rightButton.isPressed)
            DrawLine(cursorPos_prev, cursorPos, EraserRadius, Mat_EraseSpot, Color.clear);

        cursorPos_prev = cursorPos;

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
    /// Nothing while the cursor is over another element of the UI.
    /// </summary>
    private void DrawLine(Vector2 from, Vector2 to, float radius, Material material, Color color)
    {
        if (!InputGate.IsOnBlocker(to))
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
