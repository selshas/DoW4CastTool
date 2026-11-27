using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Prefab("Prefabs/FactionSelector")]
[RequireComponent(typeof(ToggleGroup))]
public class FactionSelector : LoadoutSelector<FactionData>
{
    protected override IList<FactionData> CollectData()
    {
        var factions = FactionDataLoader.Instance.Factions.OrderBy(x => x.Key).Select(x => x.Value).ToArray();
        return factions;
    }

    protected override void OnOptionLoaded(Transform child, FactionData data, int index)
    {
        var toggle = child.GetComponent<Toggle>();
        toggle.group = toggleGroup;
        ((RawImage)toggle.targetGraphic).texture = data.SymbolTexture;

        toggle.onValueChanged.AddListener((isOn) =>
        {
            if (!isOn)
                return;

            OnSelectionChanged.Invoke(data);
        });

        toggle.SetIsOnWithoutNotify(data.Name == playerData.FactionName);

        return;
    }

}