using UnityEngine;

[AddComponentMenu("Tournament/Popups/EntryEditor/PlayerCardDraggableSys")]
public class TournamentEntryEditorPlayerCardDraggableSystem : DraggableSystem<PlayerCardDraggable, PlayerSlot_new>
{
    public RingGauge handlingCursor;

    protected override void Start()
    {
        base.Start();

        handlingCursor.gameObject.SetActive(false);

        OnItemPressed.AddListener((system, draggable, ped) =>
        {
            handlingCursor.gameObject.SetActive(true);
        });
        OnItemReleased.AddListener((system, draggable, ped) =>
        {
            handlingCursor.gameObject.SetActive(false);
        });
        OnItemHolding.AddListener((system, draggable, ped) =>
        {
            var camera = system.GetDefaultCamera();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(((RectTransform)handlingCursor.transform), ped.position, camera, out var localPoint);
            ((RectTransform)handlingCursor.transform).anchoredPosition += localPoint;
            handlingCursor.FillAmount = system.HoldingTimeNormalized;
        });

        OnItemHandled.AddListener((system, draggable) =>
        {
            handlingCursor.gameObject.SetActive(true);
            var rectTransform = (RectTransform)handlingCursor.transform;
            var screenPos = Vector2.zero;

            var camera = GetDefaultCamera();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPos, camera, out var localPoint);

            rectTransform.anchoredPosition = localPoint;
        });
        OnItemUnhandled.AddListener((system, draggable) => draggable.RevertPosition());
    }

    public PlayerCardDraggable CreateItem()
    {
        var prefabPath = "Prefabs/PlayerCardEditor";
        var prefab = Resources.Load<GameObject>(prefabPath);
        var playerCardObj = Instantiate(prefab, FloatingLayer);
        var playerCardEditor = playerCardObj.GetComponent<PlayerCardEditorForm>();
        playerCardEditor.Draggable.DraggableSystem = this;

        return playerCardEditor.Draggable;
    }
}