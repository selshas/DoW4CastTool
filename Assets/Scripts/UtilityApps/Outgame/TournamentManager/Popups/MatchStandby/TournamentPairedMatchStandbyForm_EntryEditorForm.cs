using UnityEngine;
using UnityEngine.UI;

public class TournamentPairedMatchStandbyForm_EntryEditorForm : UIForm<Tournament.Entry>
{
    private ComponentValueCache<Selectable, bool> selectableCache;
    [SerializeField] private RectTransform playerSlots;
    private PlayerCardEditorForm[] playerCardForms;

    private void Awake()
    {
        selectableCache = new ComponentValueCache<Selectable, bool>(gameObject);
        selectableCache.OnCache = (x) => 
        {
            var interactable = x.interactable;
            x.interactable = false;
            return interactable;
        };
        selectableCache.OnRestore = (x, cachedState) => x.interactable = cachedState;

        playerCardForms = GetComponentsInChildren<PlayerCardEditorForm>();
    }

    public override void SetData(Tournament.Entry data)
    {
        base.SetData(data);
        selectableCache.Cache();

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        for (var i = 0; i < playerSlots.childCount; i++)
        {
            if (i >= data.PlayerIndices.Count)
            {
                playerSlots.GetChild(i).gameObject.SetActive(false);
                continue;
            }

            var playerIndex = data.PlayerIndices[i];
            playerCardForms[i].SetData(playerIndex);
            playerSlots.GetChild(i).gameObject.SetActive(true);
        }
    }

}
