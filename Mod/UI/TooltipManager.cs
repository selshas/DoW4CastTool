using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// Shows the tooltip of the target under the cursor, after a moment; at once when another one was shown just before.
/// </summary>
public class TooltipManager : UIElement
{
    public float DampenerIncrement;
    public float DampenerReleasing;
    public float DampeningTime;
    public float BufferTime;

    private RectTransform rootRect; // A point at the canvas's lower-left corner, the frame hanging from it.
    private RectTransform frameRect;
    private TextMeshProUGUI text;

    private TooltipTarget target;
    private float dampener; // Seconds toward DampeningTime, when the tooltip shows.

    /// <summary>
    /// Hides the tooltip.
    /// </summary>
    public override void Initialize()
    {
        rootRect = Transform.GetComponent<RectTransform>();
        frameRect = Transform.GetChild(0).GetComponent<RectTransform>();
        text = Transform.GetComponentInChildren<TextMeshProUGUI>(true);

        GameObject.SetActive(true);
        frameRect.gameObject.SetActive(false);

        return;
    }

    /// <summary>
    /// Follows the cursor. Called each frame.
    /// </summary>
    public void Update()
    {
        var cursorPos = Mouse.current.position.ReadValue();
        var hovered = UIPointer.GetElement(cursorPos, TooltipTarget.All);
        if (hovered != target)
        {
            target = hovered;
            frameRect.gameObject.SetActive(false);
        }

        if (target == null)
        {
            dampener = Mathf.Max(0.0f, dampener - (Time.unscaledDeltaTime * DampenerReleasing));
            return;
        }

        dampener += Time.unscaledDeltaTime * DampenerIncrement;
        if (dampener < DampeningTime)
            return;

        dampener = DampeningTime + BufferTime;
        text.text = target.Content;
        frameRect.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(frameRect); // Its size for the content.
        PlaceAt(cursorPos);

        return;
    }

    /// <summary>
    /// Places the tooltip at the screen position, readable: the frame hangs down-right from it, flips to its left or above it where it
    /// would cross the screen's edge, and stays inside the screen.
    /// </summary>
    private void PlaceAt(Vector2 screenPos)
    {
        var canvasRect = rootRect.parent.GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out var localPos);
        var pointer = localPos - canvasRect.rect.min;
        var frameSize = frameRect.rect.size;
        var canvasSize = canvasRect.rect.size;

        var x = (pointer.x + frameSize.x > canvasSize.x)
            ? pointer.x - frameSize.x
            : pointer.x;
        var y = (pointer.y - frameSize.y < 0.0f)
            ? pointer.y + frameSize.y
            : pointer.y;

        // The frame's top-left corner is at the tooltip's position (its pivot is (0, 1)).
        x = Mathf.Clamp(x, 0.0f, Mathf.Max(0.0f, canvasSize.x - frameSize.x));
        y = Mathf.Clamp(y, Mathf.Min(frameSize.y, canvasSize.y), canvasSize.y);
        rootRect.anchoredPosition = new Vector2(x, y);

        return;
    }
}
