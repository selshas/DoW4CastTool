using UnityEngine;

public abstract class Popup : MonoBehaviour
{
    public enum PopupState
    { 
        Opening = 1,
        Opened = 2,
        Closing = 3,
        Closed = 4,
    }

    public delegate void PopupButtonEvent(Popup popup);

    public PopupConfiguration Config;
    public PopupState State = PopupState.Closed;

    public float Lifetime = float.PositiveInfinity;

    /// <summary>
    /// The event calls right before <see cref="OnOpened"/> is called.
    /// </summary>
    public virtual void OnInitialize()
    {

    }

    /// <summary>
    /// Open the popup.
    /// </summary>
    public virtual void Open()
    {
        State = PopupState.Opening;
        OnOpened();
    }

    /// <summary>
    /// The event calls when the popup just has been opened.
    /// </summary>
    public virtual void OnOpened()
    {
        State = PopupState.Opened;
    }

    /// <summary>
    /// The event calls when the popup lifetime has been expired.
    /// </summary>
    public virtual void OnClosed()
    {
        State = PopupState.Closed;
        Destroy(gameObject);
    }

    /// <summary>
    /// Set the popup state to closed
    /// </summary>
    public virtual void Close()
    {
        State = PopupState.Closing;
        OnClosed();
    }
}
