using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Tournament/Popups/EntryEditor/Form")]
public class TournamentEntryEditorPopupForm : UIForm<Tournament.Entry>
{
    [SerializeField] private TournamentEntryEditorPopup editorPopup;

    public FactionSelector FactionSelector;
    public HeroSelector HeroSelector;

    private void Awake()
    {
        editorPopup = GetComponent<TournamentEntryEditorPopup>();
        for (int i = 0; i < editorPopup.playerSlotContainer.childCount; i++)
        {
            var slotTransform = (RectTransform)(editorPopup.playerSlotContainer.GetChild(i));

            var slotIndex = i;
            var playerSlot = slotTransform.GetComponent<PlayerSlot_new>();
            playerSlot.AddPlayerButton.onClick.AddListener(() => AddPlayerAt(slotIndex));
        }
    }

    public override void SetData(Tournament.Entry data)
    {
        base.SetData(data);
        
        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        
        
        // Iterate PlayerSlots
        for (int i = 0; i < editorPopup.playerSlotContainer.childCount; i++)
        {
            var slotTransform = (RectTransform)(editorPopup.playerSlotContainer.GetChild(i));

            var isEnabled = (i < data.PlayerIndices.Count);
            slotTransform.gameObject.SetActive(isEnabled);

            if (!isEnabled)
                continue;

            // PlayerSlot itself doesn't have any 
            var playerSlot = slotTransform.GetComponent<PlayerSlot_new>();
            var usingLoadoutEditor = (groupData.LoadoutRule) switch
            {
                TournamentLoadoutRule.Predetermined => true,
                TournamentLoadoutRule.Free => false,
                _ => false
            };
            playerSlot.LoadoutSpace.gameObject.SetActive(usingLoadoutEditor);

            var playerIndex = data.PlayerIndices[i];
            if (playerIndex == -1)
                continue;

            AddPlayerAt(i, playerIndex);
        }
    }

    public void AddPlayerAt(int slotIndex, int playerIndex = -1)
    {
        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        
        if (playerIndex == -1)
        {
            if (Data.PlayerIndices[slotIndex] != -1)
                throw new InvalidOperationException($"The '{nameof(PlayerSlot_new)}' '{slotIndex}' already have player data.");

            var playerData = groupData.Players[playerIndex];
            playerData = new MatchPlayer();
            playerData.FactionName = FactionDataLoader.Instance.GetRandomFactionName();
            playerData.HeroName = FactionDataLoader.Instance.GetRandomHeroName(playerData.FactionName);

            playerIndex = groupData.Players.Count;
            groupData.Players.Add(playerData);
        }

        var slotTransform = (RectTransform)editorPopup.playerSlotContainer.GetChild(slotIndex);
        LayoutRebuilder.ForceRebuildLayoutImmediate(slotTransform);

        var playerSlot = slotTransform.GetComponent<PlayerSlot_new>();
        if (playerSlot.AttachedPlayerCard != null)
            throw new InvalidOperationException($"The PlayerSlot '{slotIndex}' already have attached '{nameof(PlayerCard)}'.");

        var draggable = editorPopup.draggableSystem.CreateItem();
        playerSlot.AttachPlayerCard(draggable.PlayerCard);  

        // Because draggable is not necessarily used to be at the root object of the prefab,
        // PlayerCardEditorForm may not in the same object where the draggable is.
        var playerCardEditorForm = draggable.PlayerCard.GetComponent<PlayerCardEditorForm>();
        playerCardEditorForm.SetData(playerIndex);
        playerCardEditorForm.FactionSelector = FactionSelector;
        playerCardEditorForm.HeroSelector = HeroSelector;

        var usingLoadoutEditor = (groupData.LoadoutRule) switch
        {
            TournamentLoadoutRule.Predetermined => true,
            TournamentLoadoutRule.Free => false,
            _ => false
        };
        playerCardEditorForm.UseLoadoutEditor(usingLoadoutEditor);
    }

    public override void Submit()
    {
        var playerSlotContainer = editorPopup.playerSlotContainer;
        var reorderedList = new List<int>(Data.PlayerIndices.Count);
        for (int i = 0; i < Data.PlayerIndices.Count; i++)
        {
            var slotTransform = (RectTransform)playerSlotContainer.GetChild(i);
            var playerSlot = slotTransform.GetComponent<PlayerSlot_new>();
            if (playerSlot.AttachedPlayerCard == null)
            {
                reorderedList.Add(-1);
                continue;
            }

            var playerCardEditorForm = playerSlot.AttachedPlayerCard.GetComponent<PlayerCardEditorForm>();
            playerCardEditorForm.Submit();

            reorderedList.Add(playerCardEditorForm.Data);
        }

        for (var i = 0; i < reorderedList.Count; i++)
            Data.PlayerIndices[i] = reorderedList[i];

        base.Submit();
    }
}
