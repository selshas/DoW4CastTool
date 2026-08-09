using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Events;

/// <summary>
/// Draggable System offers its own object group which is controlled by the system exclusively. 
/// </summary>
public abstract class DraggableSystem : MonoBehaviour
{
    [field: SerializeField]
    public RectTransform FloatingLayer { get; set; }

    protected Canvas rootCanvas;
    protected GraphicRaycaster raycaster;

    public Camera CanvasCamera;

    public PointerEventData CachedPointerEventData;

    protected DraggableUIElement handlingItem;
    public bool IsItemHandling
        => (handlingItem != null);

    [Range(0.0f, 4.0f)]
    [field: SerializeField]
    public float HoldingTimeToHandle { get; set; } = 0.0f;
    public float HoldingTime { get; protected set; } = 0.0f;
    public float HoldingTimeNormalized
    {
        get
        {
            if (!IsItemHolding)
                return 0;

            return Mathf.Clamp01(HoldingTime / HoldingTimeToHandle);
        }
    }
    protected DraggableUIElement holdingItem;
    public bool IsItemHolding 
        => (holdingItem != null);

    public bool SnappingPivotToCursor = false;
    public Vector2 SnapOffset = Vector2.zero;

    protected virtual void Start()
    {
        rootCanvas = GetComponentsInParent<Canvas>().FirstOrDefault(x => x.isRootCanvas);
        raycaster = GetComponentInParent<GraphicRaycaster>();
    }

    /// <summary>
    /// Counts holdingtTime and handles held item.
    /// </summary>
    protected virtual void Update()
    {
        if (!IsItemHolding)
            return;

        HoldingTime += Time.deltaTime;

        if (HoldingTime < HoldingTimeToHandle)
            return;

        HandleItem(holdingItem);
        UnholdItem(CachedPointerEventData);

        return;
    }

    public Camera GetDefaultCamera()
    {
        return (rootCanvas.renderMode) switch
        {
            RenderMode.ScreenSpaceCamera => Camera.main,
            RenderMode.WorldSpace => Camera.main,
            RenderMode.ScreenSpaceOverlay => null,
            _ => null,
        };
    }

    public virtual void HoldItem(DraggableUIElement holdingItem, PointerEventData eventData)
    {
        if (this.holdingItem == holdingItem)
            return;

        this.holdingItem = holdingItem;
        HoldingTime = 0.0f;

        CachedPointerEventData = eventData;

        return;
    }
    public virtual void UnholdItem(PointerEventData eventData)
    {
        holdingItem = null;
        HoldingTime = 0.0f;

        CachedPointerEventData = null;

        return;
    }

    public virtual void HandleItem(DraggableUIElement item)
    {
        if (IsItemHandling)
            return;

        if (item == null)
        {
            UnhandleItem(CachedPointerEventData);
            return;
        }

        handlingItem = item;
        handlingItem.DisableRaycastTargets();

        if (FloatingLayer != null)
            handlingItem.SlaveTransform.transform.SetParent(FloatingLayer, true);

        return;
    }
    public virtual void UnhandleItem(PointerEventData eventData)
    {
        handlingItem.RestoreRaycastTargetState();
        handlingItem = null;

        return;
    }

    public void SetHandlingItemPosition(Vector2 position)
    {
        if (handlingItem == null)
            return;

        var camera = (CanvasCamera == null)
            ? GetDefaultCamera()
            : CanvasCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)handlingItem.transform, position, camera, out var cursorOffset);
        handlingItem.SlaveTransform.anchoredPosition += (cursorOffset + SnapOffset);

        return;
    }

    public void UpdateHandlingItemPosition(PointerEventData ped)
    {
        if (SnappingPivotToCursor)
        {
            SetHandlingItemPosition(ped.position);
            return;
        }

        if (handlingItem == null)
            return;

        handlingItem.SlaveTransform.anchoredPosition += ped.delta;

        return;
    }

}

/// <summary>
/// Draggable System only supports drag event.
/// </summary>
public abstract class DraggableSystem<Draggable> : DraggableSystem where Draggable : DraggableUIElement
{
    #region Events
    /// <summary>
    /// The event triggers when the pointer pressed on the draggable.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable>, Draggable, PointerEventData> OnItemPressed = new UnityEvent<DraggableSystem<Draggable>, Draggable, PointerEventData>();
    /// <summary>
    /// The event triggers when the pointer released the draggable without handling.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable>, Draggable, PointerEventData> OnItemReleased = new UnityEvent<DraggableSystem<Draggable>, Draggable, PointerEventData>();
    /// <summary>
    /// The event triggers when the pointer 
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable>, Draggable, PointerEventData> OnItemHolding = new UnityEvent<DraggableSystem<Draggable>, Draggable, PointerEventData>();

    /// <summary>
    /// The event triggers when the draggable is handled by the pointer.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable>, Draggable> OnItemHandled = new UnityEvent<DraggableSystem<Draggable>, Draggable>();
    /// <summary>
    /// The event triggers when the pointer is released while it handles any draggable.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable>, Draggable> OnItemUnhandled = new UnityEvent<DraggableSystem<Draggable>, Draggable>();
    /// <summary>
    /// The event triggers for each frame while the pointer is handling draggable item.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable>, Draggable> OnItemHandling = new UnityEvent<DraggableSystem<Draggable>, Draggable>();
    #endregion Events

    public Draggable HandlingItem => (Draggable)handlingItem;
    public Draggable HoldingItem => (Draggable)holdingItem;

    protected override void Update()
    {
        base.Update();

        if (!IsItemHolding)
            return;

        OnItemHolding.Invoke(this, HoldingItem, CachedPointerEventData);

        return;
    }

    public override void HoldItem(DraggableUIElement holdingItem, PointerEventData eventData)
    {
        base.HoldItem(holdingItem, eventData);
        OnItemPressed.Invoke(this, (Draggable)holdingItem, eventData);

        return;
    }

    public override void UnholdItem(PointerEventData eventData)
    {
        base.UnholdItem(eventData);
        OnItemReleased.Invoke(this, (Draggable)holdingItem, eventData);

        return;
    }

    public override void HandleItem(DraggableUIElement item)
    {
        base.HandleItem(item);

        SetHandlingItemPosition(Pointer.current.position.value);

        OnItemHandled.Invoke(this, HandlingItem);

        return;
    }

    public override void UnhandleItem(PointerEventData eventData)
    {
        if (HandlingItem != null)
            OnItemUnhandled.Invoke(this, HandlingItem);

        base.UnhandleItem(eventData);

        return;
    }

}

/// <summary>
/// Draggable System supports drag and drop event.
/// </summary>
public abstract class DraggableSystem<Draggable, Receiver> : DraggableSystem where Draggable : DraggableUIElement<Draggable, Receiver> where Receiver : DraggableUIElementReceiver<Draggable, Receiver>
{
    #region Events
    /// <summary>
    /// The event triggers when the pointer pressed on the draggable.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable, PointerEventData> OnItemPressed = new UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable, PointerEventData>();
    /// <summary>
    /// The event triggers when the pointer released the draggable without handling.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable, PointerEventData> OnItemReleased = new UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable, PointerEventData>();
    /// <summary>
    /// The event triggers when the pointer 
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable, PointerEventData> OnItemHolding = new UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable, PointerEventData>();

    /// <summary>
    /// The event triggers when the draggable is handled by the pointer.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable> OnItemHandled = new UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable>();
    /// <summary>
    /// The event triggers when the pointer is released without successful drop.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable> OnItemUnhandled = new UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable>();
    /// <summary>
    /// The event triggers for each frame while the pointer is handling draggable item.
    /// </summary>
    public UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable> OnItemHandling = new UnityEvent<DraggableSystem<Draggable, Receiver>, Draggable>();
    #endregion Events

    public Draggable HandlingItem => (Draggable)handlingItem;
    public Draggable HoldingItem => (Draggable)holdingItem;

    protected override void Update()
    {
        base.Update();

        if (!IsItemHolding)
            return;

        OnItemHolding.Invoke(this, HoldingItem, CachedPointerEventData);

        return;
    }

    public override void HoldItem(DraggableUIElement holdingItem, PointerEventData eventData)
    {
        base.HoldItem(holdingItem, eventData);
        OnItemPressed.Invoke(this, (Draggable)holdingItem, eventData);

        return;
    }

    public override void UnholdItem(PointerEventData eventData)
    {
        base.UnholdItem(eventData);
        OnItemReleased.Invoke(this, (Draggable)holdingItem, eventData);

        return;
    }

    public override void HandleItem(DraggableUIElement item)
    {
        base.HandleItem(item);

        SetHandlingItemPosition(Pointer.current.position.value);

        OnItemHandled.Invoke(this, HandlingItem);

        return;
    }

    public override void UnhandleItem(PointerEventData eventData)
    {
        if (!IsItemHandling)
            return;

        if (!DropItem(eventData))
            OnItemUnhandled.Invoke(this, (Draggable)handlingItem);

        base.UnhandleItem(eventData);

        return;
    }

    public bool DropItem(PointerEventData eventData)
    {
        if (eventData == null)
            return false;

        var receiver = DetectReceiver(eventData);
        if (receiver == null)
            return false;
        
        receiver.OnItemLeave.Invoke(HandlingItem, (Receiver)receiver);
        var dropResult = false;
        if (receiver.OnItemDropped != null)
            dropResult = receiver.OnItemDropped(HandlingItem, (Receiver)receiver);

        return dropResult;
    }

    private DraggableUIElementReceiver<Draggable, Receiver> DetectReceiver(PointerEventData ped)
    {
        if (handlingItem == null)
            return null;

        var results = new List<RaycastResult>();
        raycaster.Raycast(ped, results);

        if (results.Count == 0)
            return null;

        var detectedReceiver = results
            .OrderBy(x => x.distance)
            .Select(x => x.gameObject.GetComponent<Receiver>())
            .Where(x => x != null && x.DraggableSystem == handlingItem.DraggableSystem)
            .FirstOrDefault();

        if (detectedReceiver == default)
            return null;

        return detectedReceiver;
    }

}