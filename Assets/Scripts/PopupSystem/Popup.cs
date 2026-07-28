using UnityEngine;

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
        if (State == PopupState.Destroying)
            Destroy(gameObject);

        State = PopupState.Closed;
    }

    /// <summary>
    /// Set the popup state to closed
    /// </summary>
    public virtual void Close(bool destroyAfter = true)
    {
        State = destroyAfter ? PopupState.Destroying : PopupState.Closing;
        OnClosed();
    }

    public virtual void Close()
        => Close(true);
}
