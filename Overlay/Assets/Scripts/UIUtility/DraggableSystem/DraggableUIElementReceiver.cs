using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>
/// Draggable Receiver. When the paired draggable is dropped on the area, the receiver triggers <see cref="DraggableUIElementReceiver{Draggable, Receiver}.OnItemDropped"/>
/// </summary>
public abstract class DraggableUIElementReceiver<Draggable, Receiver> : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler where Draggable : DraggableUIElement<Draggable, Receiver> where Receiver : DraggableUIElementReceiver<Draggable, Receiver>
{
    public delegate bool ReceiverItemDropEvent(Draggable item, Receiver receiver);

    public DraggableSystem<Draggable, Receiver> DraggableSystem;

    private RectTransform rectTransform;

    /// <summary>
    /// The event triggers when the <see cref="DraggableUIElement"/> hovers on the Receiver.
    /// </summary>
    public UnityEvent<Draggable, Receiver> OnItemHover;
    /// <summary>
    /// The event triggers when the hovered <see cref="DraggableUIElement"/> has left from the Receiver.
    /// </summary>
    public UnityEvent<Draggable, Receiver> OnItemLeave;
    /// <summary>
    /// The event triggers when the handling draggable has been dropped onto the Receiver
    /// </summary>
    public ReceiverItemDropEvent OnItemDropped;

    private void Start()
    {
        rectTransform = (RectTransform)transform;

        return;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!DraggableSystem.IsItemHandling)
            return;

        OnItemHover.Invoke(DraggableSystem.HandlingItem, (Receiver)this);

        return;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!DraggableSystem.IsItemHandling)
            return;

        OnItemLeave.Invoke(DraggableSystem.HandlingItem, (Receiver)this);

        return;
    }

}