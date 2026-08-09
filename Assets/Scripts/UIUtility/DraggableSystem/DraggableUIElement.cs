using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The UI element supports draggable feature.
/// </summary>
public abstract class DraggableUIElement : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler, IPointerExitHandler
{
    public DraggableSystem DraggableSystem;

    protected bool dragEventTrigger = false;

    protected RectTransform rectTransform;

    public RectTransform SlaveTransform
    {
        get => (slaveTransform == null) ? (RectTransform)transform : slaveTransform;
        set => slaveTransform = value;
    }
    [SerializeField] protected RectTransform slaveTransform = null;

    public virtual void OnPointerDown(PointerEventData eventData)
    {
        IsDragApplied = false;
        DraggableSystem?.HoldItem(this, eventData);
    }

    public virtual void OnPointerUp(PointerEventData eventData)
        => DraggableSystem?.UnholdItem(eventData);

    public virtual void OnPointerExit(PointerEventData eventData)
        => DraggableSystem?.UnholdItem(eventData);

    protected bool IsDragApplied = false;

    private Dictionary<Graphic, bool> raycastTargetStateCache = new Dictionary<Graphic, bool>(); 

    /// <summary>
    /// Flag on if any positional movement has been applied while the system is handling <see cref="DraggableUIElement"/>.
    /// </summary>
    public virtual void OnDrag(PointerEventData eventData)
    {
        dragEventTrigger = false;

        if (DraggableSystem == null)
            return;

        if (!eventData.dragging)
            return;

        if (DraggableSystem.IsItemHandling)
            IsDragApplied = true;

        dragEventTrigger = true;

        return;
    }

    public virtual void OnEndDrag(PointerEventData eventData)
    {
        dragEventTrigger = false;

        if (DraggableSystem == null)
            return;

        dragEventTrigger = true;

        return;
    }

    public void DisableRaycastTargets()
    {
        var graphics = new List<Graphic>();
        var rootGraphic = SlaveTransform.GetComponent<Graphic>();
        if (rootGraphic != null)
            graphics.Add(rootGraphic);

        rootGraphic.GetComponentsInChildren(true, graphics);

        foreach (var graphic in graphics)
        {
            raycastTargetStateCache.TryAdd(graphic, graphic.raycastTarget);
            graphic.raycastTarget = false;
        }

        return;
    }

    public void RestoreRaycastTargetState()
    {
        foreach (var cache in raycastTargetStateCache)
            cache.Key.raycastTarget = cache.Value;

        raycastTargetStateCache.Clear();

        return;
    }

}

/// <summary>
/// Draggable without Receiver
/// </summary>
public abstract class DraggableUIElement<Draggable> : DraggableUIElement where Draggable : DraggableUIElement<Draggable>
{
    protected virtual void Start()
    {
        rectTransform = (RectTransform)transform;

        return;
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        var system = ((DraggableSystem<Draggable>)DraggableSystem);
        system.OnItemPressed.Invoke(system, (Draggable)this, eventData);

        base.OnPointerDown(eventData);

        return;
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        var system = ((DraggableSystem<Draggable>)DraggableSystem);
        system.OnItemReleased.Invoke(system, (Draggable)this, eventData);

        if (system.IsItemHandling)
        {
            system.UnhandleItem(eventData);
            system.OnItemUnhandled.Invoke(system, (Draggable)this);
        }

        base.OnPointerUp(eventData);

        return;
    }

    public override void OnDrag(PointerEventData eventData)
    {
        base.OnDrag(eventData);

        var system = ((DraggableSystem<Draggable>)DraggableSystem);
        if (system.HoldingTime > 0.0f)
            system.OnItemHolding.Invoke(system, (Draggable)this, eventData);

        if (!dragEventTrigger)
            return;

        if (system.HandlingItem != this)
            return;

        system.UpdateHandlingItemPosition(eventData);

        return;
    }

    public override void OnEndDrag(PointerEventData eventData)
    {
        base.OnEndDrag(eventData);
        if (!dragEventTrigger)
            return;

        var system = ((DraggableSystem<Draggable>)DraggableSystem);
        if (system.HandlingItem != this)
            return;

        system.UnhandleItem(eventData);

        return;
    }

}

/// <summary>
/// Draggable with Receiver
/// </summary>
public abstract class DraggableUIElement<Draggable, Receiver> : DraggableUIElement where Draggable : DraggableUIElement<Draggable, Receiver> where Receiver : DraggableUIElementReceiver<Draggable, Receiver>
{
    protected virtual void Start()
    {
        rectTransform = (RectTransform)transform;

        return;
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        var system = ((DraggableSystem<Draggable, Receiver>)DraggableSystem);
        system.OnItemPressed.Invoke(system, (Draggable)this, eventData);

        base.OnPointerDown(eventData);

        return;
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        var system = ((DraggableSystem<Draggable, Receiver>)DraggableSystem);
        system.OnItemReleased.Invoke(system, (Draggable)this, eventData);

        system.UnhandleItem(eventData);

        base.OnPointerUp(eventData);

        return;
    }

    public override void OnDrag(PointerEventData eventData)
    {
        base.OnDrag(eventData);

        var system = ((DraggableSystem<Draggable, Receiver>)DraggableSystem);
        if (!dragEventTrigger)
            return;

        if (system.HandlingItem != this)
            return;

        system.UpdateHandlingItemPosition(eventData);

        return;
    }

    public override void OnEndDrag(PointerEventData eventData)
    {
        base.OnEndDrag(eventData);
        if (!dragEventTrigger)
            return;

        var system = ((DraggableSystem<Draggable, Receiver>)DraggableSystem);
        if (system.HandlingItem != this)
            return;

        system.UnhandleItem(eventData);

        return;
    }

}