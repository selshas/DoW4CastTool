using System.Collections;
using UnityEngine;

/// <summary>
/// Base class of Popup implementation. 
/// <see cref="Closing()"/> have resposibility to control closing animation, 
/// </summary>
public abstract class Popup : MonoBehaviour
{
    public enum PopupState
    { 
        Opening = 1,
        Opened = 2,
        Closing = 3,
        Destroying = 4,
        Closed = 5,
    }


    [HideInInspector]
    public int LayerId = -1;

    [HideInInspector]
    public PopupState State = PopupState.Closed;


    public delegate void PopupButtonEvent(Popup popup);

    public PopupConfiguration Config;

    public float Lifetime = float.PositiveInfinity;

    private Coroutine openCloseAnimation;

    /// <summary>
    /// The event calls right before <see cref="OnOpened"/> is called.
    /// </summary>
    public virtual void ApplyPopupConfig()
    {

    }

    /// <summary>
    /// Open the popup.
    /// </summary>
    public virtual void Open()
    {
        State = PopupState.Opening;

        OnOpened();
        if (openCloseAnimation != null)
            StopCoroutine(openCloseAnimation);

        openCloseAnimation = StartCoroutine(Opening());

        return;
    }

    /// <summary>
    /// The event which is called immediately when Open() is called. no matter if it is manual opening or queued opening.
    /// </summary>
    public virtual void OnOpened()
    {
    }

    /// <summary>
    /// The event which is called immediately when Close() is called, no matter if it is manual closing or lifetime expiry.
    /// </summary>
    public virtual void OnClosed()
    {
    }

    /// <summary>
    /// The Coroutine which has resposiblility to control opening sequence.
    /// </summary>
    protected virtual IEnumerator Opening()
    {
        State = PopupState.Opened;

        yield break;
    }

    /// <summary>
    /// The Coroutine which has resposiblility to control closing sequence before the next queued popup is opened.
    /// </summary>
    protected virtual IEnumerator Closing()
    {
        if (State == PopupState.Destroying)
            Destroy(gameObject);

        State = PopupState.Closed;
        
        yield break;
    }

    /// <summary>
    /// Reserve to close the popup
    /// </summary>
    public void Close(bool destroyImmediately)
    {
        State = destroyImmediately ? PopupState.Destroying : PopupState.Closing;

        OnClosed();

        if (openCloseAnimation != null)
            StopCoroutine(openCloseAnimation);

        openCloseAnimation = StartCoroutine(Closing());

        return;
    }

    /// <summary>
    /// Reserve to close the popup. Override to customize default behavior.
    /// </summary>
    public virtual void Close()
        => Close(true);
}
