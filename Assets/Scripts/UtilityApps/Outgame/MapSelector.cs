using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapSelector : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown_Map;
    [SerializeField] private RawImage image_MapPreview;
    [SerializeField] private GameObject warningMsg;

    private MapDataLoader.FilterCondition filterCondition;
    private List<MapData> filteredMaps = new List<MapData>();
    public MapData SelectedMap;

    void Awake()
    {
        dropdown_Map.onValueChanged.AddListener(OnMapSelected);
        ApplyMapPreview(null);

        return;
    }

    /// <summary>
    /// Rebuilds map dropdown from filtered map list. Shows warning if stored map is incompatible.
    /// </summary>
    public void RefreshMapDropdown(MapDataLoader.FilterCondition condition)
    {
        filterCondition = condition;
        filteredMaps = MapDataLoader.Instance.GetByFilter(condition);

        dropdown_Map.onValueChanged.RemoveListener(OnMapSelected);
        dropdown_Map.ClearOptions();

        var options = new List<string> { "<color=#888888><i>Choose the map</i></color>" };
        {
            // If the currently selected map is not compatible with the given conditons, add current map as the first item of the dropdown but red.
            if (SelectedMap != null)
            {
                var compatibility = (SelectedMap != null) && filteredMaps.Contains(SelectedMap);
                if (!compatibility)
                {
                    options.Add($"<color=#CC6666><s>{SelectedMap.Name}</s></color>");
                    filteredMaps.Insert(0, SelectedMap);
                }
            }

            foreach (var map in filteredMaps)
                options.Add(map.Name);
        }
        dropdown_Map.AddOptions(options);
        dropdown_Map.onValueChanged.AddListener(OnMapSelected);

        dropdown_Map.value = (filteredMaps.IndexOf(SelectedMap) + 1);

        return;
    }

    /// <summary>
    /// Handles dropdown selection. Updates stored map and refreshes preview.
    /// </summary>
    private void OnMapSelected(int itemIndex)
    {
        if (itemIndex == 0)
        {
            SelectedMap = null;

            warningMsg.SetActive(false);
        }
        else
        {
            var mapIndex = (itemIndex - 1);
            SelectedMap = filteredMaps[mapIndex];

            var isIncompatible = !MapDataLoader.Instance.IsCompatible(SelectedMap, filterCondition);
            var isOurOfRange = (mapIndex < 0 || mapIndex >= filteredMaps.Count);
            warningMsg.SetActive(isIncompatible || isOurOfRange);
        }

        ApplyMapPreview(SelectedMap);

        return;
    }

    private void ApplyMapPreview(MapData mapData)
    {
        if (mapData != null)
        {
            image_MapPreview.texture = mapData.MinimapTexture;
            image_MapPreview.color = Color.white;
        }
        else
        {
            image_MapPreview.texture = MapDataLoader.NotFoundTexture;
            image_MapPreview.color = Color.white;
        }

        return;
    }

}