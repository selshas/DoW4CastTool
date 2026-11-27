using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[Prefab("Prefabs/HeroSelector")]
[RequireComponent(typeof(ToggleGroup))]
public class HeroSelector : LoadoutSelector<HeroData>
{
    protected override IList<HeroData> CollectData()
    {
        var factionData = FactionDataLoader.Instance.Factions[playerData.FactionName];
        var heroes = factionData.Heroes.OrderBy(x => x.Key).Select(x => x.Value).ToArray();
        return heroes;
    }

    protected override void OnOptionLoaded(Transform child, HeroData data, int index)
    {
        var toggle = child.GetComponent<Toggle>();
        toggle.group = toggleGroup;
        ((RawImage)toggle.targetGraphic).texture = data.PortraitTexture;

        var heroName = data.Name;
        toggle.onValueChanged.AddListener((isOn) =>
        {
            if (!isOn)
                return;

            OnSelectionChanged.Invoke(data);
        });

        toggle.SetIsOnWithoutNotify(data.Name == playerData.HeroName);

        return;
    }

}