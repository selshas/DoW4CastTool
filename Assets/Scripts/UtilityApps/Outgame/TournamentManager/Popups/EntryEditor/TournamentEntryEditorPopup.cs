using UnityEngine;

[Prefab("Prefabs/Tournament/Popups/TournamentEntryEditor")]
[AddComponentMenu("Tournament/Popups/EntryEditor/Popup")]
public partial class TournamentEntryEditorPopup : Popup
{
    public RectTransform playerSlotContainer;
    public TournamentEntryEditorPlayerCardDraggableSystem draggableSystem;

    public TournamentEntryEditorPopupForm Form;
}
