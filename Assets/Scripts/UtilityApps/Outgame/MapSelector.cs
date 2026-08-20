using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MapSelector : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown_map;
    [SerializeField] private RawImage image_MapPreview;
    [SerializeField] private GameObject warningMsg;

    private MapDataLoader.FilterCondition filterCondition;
    private List<MapData> filteredMaps = new List<MapData>();
    public MapData SelectedMap;

    public UnityEvent<string> OnValueChanged = new UnityEvent<string>();

    void Awake()
    {
        dropdown_map.onValueChanged.AddListener(OnMapSelected);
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

        Debug.Log($"[{nameof(MapSelector)}] Get filtered map list - MatchMode: {condition.MatchMode}, PlayerCount: {condition.PlayerCount}");
        Debug.Log($"[{nameof(MapSelector)}] {filteredMaps.Count} map has been filtered.\n{string.Join("\n", filteredMaps.Select(x => x.Name))}");

        dropdown_map.onValueChanged.RemoveListener(OnMapSelected);
        dropdown_map.ClearOptions();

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

                for (var i = (!compatibility) ? 1 : 0; i < filteredMaps.Count; i++)
                {
                    var mapData = filteredMaps[i];
                    options.Add(mapData.Name);
                }
            }
            else
            {
                for (var i = 0; i < filteredMaps.Count; i++)
                {
                    var mapData = filteredMaps[i];
                    options.Add(mapData.Name);
                }
            }
        }
        dropdown_map.AddOptions(options);
        dropdown_map.onValueChanged.AddListener(OnMapSelected);

        dropdown_map.value = (filteredMaps.IndexOf(SelectedMap) + 1);

        return;
    }

    public void SelectMap(string mapName)
    {
        SelectedMap = filteredMaps.FirstOrDefault(x => x.Name == mapName);
        if (SelectedMap == null)
        {
            ApplyMapPreview(SelectedMap);
            return;
        }

        var index = filteredMaps.IndexOf(SelectedMap);
        dropdown_map.value = (index + 1); // the first item is the label.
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

        if (SelectedMap != null)
            OnValueChanged.Invoke(SelectedMap.Name);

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