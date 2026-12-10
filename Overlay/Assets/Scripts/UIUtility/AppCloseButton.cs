using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Quits the application once the left mouse button has been held on this UI element for HoldDuration seconds. The gauge shows the
/// hold as it goes (0 ~ 1), and empties when the button is released or the pointer leaves before the end.
/// The element stays at IdleAlpha until the pointer hovers it.
/// Needs a raycast target on this object (e.g. the button's Image): the overlay takes clicks only over UI it hits (see ApplicationSetup).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class AppCloseButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public RingGauge Gauge;
    public float HoldDuration = 2.0f; // Seconds.

    [Range(0.0f, 1.0f)]
    public float IdleAlpha = 0.25f;

    private CanvasGroup canvasGroup;

    private bool holding;
    private float heldTime;

    /// <summary>
    /// Starts faded, with an empty gauge. An unassigned gauge throws: the scene is broken.
    /// </summary>
    private void Awake()
    {
        if (Gauge == null)
            throw new MissingReferenceException($"[{nameof(AppCloseButton)}] No gauge assigned on '{name}'.");

        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = IdleAlpha;

        ResetHold();

        return;
    }

    /// <summary>
    /// Shows the element fully while the pointer hovers it.
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        canvasGroup.alpha = 1.0f;

        return;
    }

    /// <summary>
    /// Starts the hold with the left button.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        holding = true;

        return;
    }

    /// <summary>
    /// Cancels the hold when the left button is released before the end.
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            ResetHold();

        return;
    }

    /// <summary>
    /// Fades the element and cancels the hold when the pointer leaves it.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        canvasGroup.alpha = IdleAlpha;
        ResetHold();

        return;
    }

    /// <summary>
    /// Fills the gauge with the held time, and quits once it is full.
    /// </summary>
    private void Update()
    {
        if (!holding)
            return;

        heldTime += Time.unscaledDeltaTime;
        ShowProgress(heldTime / HoldDuration);

        if (heldTime >= HoldDuration)
            Quit();

        return;
    }

    /// <summary>
    /// Fades the element and cancels a hold when it is hidden.
    /// </summary>
    private void OnDisable()
    {
        canvasGroup.alpha = IdleAlpha;
        ResetHold();

        return;
    }

    /// <summary>
    /// Stops the hold and empties the gauge.
    /// </summary>
    private void ResetHold()
    {
        holding = false;
        heldTime = 0.0f;
        ShowProgress(0.0f);

        return;
    }

    /// <summary>
    /// Shows the hold's progress (0 ~ 1) on the gauge: filled by it, and coloured #ff0000 times it, alpha kept at 1.
    /// </summary>
    private void ShowProgress(float progress)
    {
        Gauge.FillAmount = progress;
        Gauge.color = new Color(progress, 0.0f, 0.0f, 1.0f);

        return;
    }

    /// <summary>
    /// Terminates the application (in the editor: leaves play mode).
    /// </summary>
    private void Quit()
    {
        holding = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif

        return;
    }
}
