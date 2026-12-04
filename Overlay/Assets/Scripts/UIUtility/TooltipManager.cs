using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TooltipManager : SingletonBehaviour<TooltipManager>
{
    public float DampenerIncrement = 1.0f;
    public float DampenerReleasing = 2.0f;
    public float DampeningTime = 0.5f;

    private float DampenerTimer = 0.0f;
    public float BufferTime = 0.5f;

    private Coroutine dampening;

    private TooltipTarget target;

    private GameObject frame;
    private RectTransform frameRect;
    private TextMeshProUGUI text;

    private RectTransform rootRect; // This object: a point at the canvas's lower-left corner, the frame hanging from it (see PlaceAtPointer).
    private Vector2 pointerScreenPosition;

    public string Content 
    {
        get => text.text;
        set => SetContent(value);
    }

    protected override void OnInitialize()
    {
        text = GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
        frame = transform.GetChild(0).gameObject;
        frameRect = (RectTransform)frame.transform;
        rootRect = (RectTransform)transform;
        frame.SetActive(false);
    }

    private void SetContent(string content)
    {
        text.text = content;
    }

    public void Trigger(TooltipTarget target)
    {
        gameObject.SetActive(true);

        if (dampening != null)
            StopCoroutine(dampening);

        dampening = StartCoroutine(DampeningOn());

        this.target = target;
        SetContent(target.Content);
    }

    public void Release()
    {
        frame.SetActive(false);

        if (dampening != null)
            StopCoroutine(dampening);

        dampening = StartCoroutine(DampeningOff());
    }

    private IEnumerator DampeningOn()
    {
        while (DampenerTimer <= DampeningTime)
        {
            yield return null;
            DampenerTimer += (Time.deltaTime * DampenerIncrement);
        }

        DampenerTimer = DampeningTime + BufferTime;

        dampening = null;

        frame.SetActive(true);
        PlaceAtPointer(); // With the frame's size for its new content.
    }

    private IEnumerator DampeningOff()
    {
        while (DampenerTimer > 0)
        {
            yield return null;
            DampenerTimer -= (Time.deltaTime * DampenerReleasing);
        }

        DampenerTimer = 0;

        dampening = null;
    }

    /// <summary>
    /// Follows the pointer (see PlaceAtPointer).
    /// </summary>
    public void PositionUpdate(PointerEventData eventData)
    {
        pointerScreenPosition = eventData.position;
        PlaceAtPointer();

        return;
    }

    /// <summary>
    /// Places the tooltip at the pointer, always readable on the screen: the frame hangs down-right from the pointer, flips to its left
    /// or above it where it would cross the right or bottom edge, and stays inside the canvas when it is larger than the space left.
    /// Positions are in canvas units (the CanvasScaler's), from the canvas's lower-left corner (the tooltip's anchor).
    /// </summary>
    private void PlaceAtPointer()
    {
        var canvasRect = (RectTransform)rootRect.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pointerScreenPosition, null, out var pointerLocal); // Screen space overlay: no camera.
        var pointer = pointerLocal - canvasRect.rect.min;

        if (frame.activeInHierarchy)
            LayoutRebuilder.ForceRebuildLayoutImmediate(frameRect); // Its ContentSizeFitter's size for the current content.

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
