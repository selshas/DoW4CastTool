using UnityEngine;

public class MatchSetupForm_PlayerViewDraggableSystem : DraggableSystem<PlayerViewDraggable, PlayerSlot>
{
    public RingGauge HandlingCursor;

    protected override void Start()
    {
        base.Start();

        if (HandlingCursor != null)
            HandlingCursor.gameObject.SetActive(false);

        OnItemPressed.AddListener((system, draggable, ped) =>
        {
            if (HandlingCursor == null)
                return;

            HandlingCursor.gameObject.SetActive(true);
        });
        OnItemReleased.AddListener((system, draggable, ped) =>
        {
            if (HandlingCursor == null)
                return;

            HandlingCursor.gameObject.SetActive(false);
        });

        OnItemHolding.AddListener((system, item, ped) =>
        {
            if (HandlingCursor == null)
                return;

            var camera = system.GetDefaultCamera();
            var cursorTransform = (RectTransform)HandlingCursor.transform;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(cursorTransform, ped.position, camera, out var localPoint);
            cursorTransform.anchoredPosition += localPoint;

            HandlingCursor.FillAmount = system.HoldingTimeNormalized;

            return;
        });

        OnItemHandled.AddListener((system, draggable) =>
        {
            if (HandlingCursor == null)
                return;

            HandlingCursor.gameObject.SetActive(false);
        });
        OnItemUnhandled.AddListener((system, draggable) => draggable.RevertPosition());

        return;
    }
}