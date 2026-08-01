using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapSelector : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown_Map;
    [SerializeField] private RawImage image_MapPreview;
    [SerializeField] private GameObject warningMsg;

    private List<MapData> filteredMaps = new List<MapData>();
    private MapData incompatibleStoredMap;

    void Awake()
    {
        dropdown_Map.onValueChanged.AddListener(OnMapSelected);
    }

    /// <summary>
    /// Rebuilds map dropdown from filtered map list. Shows warning if stored map is incompatible.
    /// </summary>
    public void RefreshMapDropdown(MatchMode matchMode, int playerCount)
    {
        var matchData = MatchDataManager.Instance;
        filteredMaps = MapDataLoader.GetByFilter(matchMode, playerCount);

        dropdown_Map.onValueChanged.RemoveListener(OnMapSelected);
        dropdown_Map.ClearOptions();

        var storedMap = matchData.CurrentMap;
        var compatible = (storedMap != null) && filteredMaps.Contains(storedMap);
        incompatibleStoredMap = (storedMap != null && !compatible)
            ? storedMap
            : null;

        var options = new List<string> { "<color=#888888><i>Choose the map</i></color>" };

        if (incompatibleStoredMap != null)
            options.Add($"<color=#CC6666><s>{incompatibleStoredMap.Name}</s></color>");

        foreach (var map in filteredMaps)
            options.Add(map.Name);

        dropdown_Map.AddOptions(options);
        dropdown_Map.interactable = true;

        if (compatible)
        {
            dropdown_Map.SetValueWithoutNotify(filteredMaps.IndexOf(storedMap) + 1);
            warningMsg.SetActive(false);
        }
        else if (incompatibleStoredMap != null)
        {
            dropdown_Map.SetValueWithoutNotify(1);
            warningMsg.SetActive(true);
        }
        else
        {
            dropdown_Map.SetValueWithoutNotify(0);
            warningMsg.SetActive(false);
        }

        ApplyMapPreview(storedMap);

        dropdown_Map.onValueChanged.AddListener(OnMapSelected);
    }

    /// <summary>
    /// Handles dropdown selection. Updates stored map and refreshes preview.
    /// </summary>
    private void OnMapSelected(int index)
    {
        var matchData = MatchDataManager.Instance;
        var mapOffset = 1 + ((incompatibleStoredMap != null) ? 1 : 0);
        var mapIndex = index - mapOffset;

        if (index == 0)
        {
            matchData.CurrentMap = null;
            warningMsg.SetActive(false);
        }
        else if (incompatibleStoredMap != null && index == 1)
        {
            matchData.CurrentMap = incompatibleStoredMap;
            warningMsg.SetActive(true);
        }
        else if (mapIndex >= 0 && mapIndex < filteredMaps.Count)
        {
            matchData.CurrentMap = filteredMaps[mapIndex];
            warningMsg.SetActive(false);
        }
        else
        {
            matchData.CurrentMap = null;
            warningMsg.SetActive(false);
        }

        ApplyMapPreview(matchData.CurrentMap);
    }

    private void ApplyMapPreview(MapData map)
    {
        if (map != null)
        {
            image_MapPreview.texture = map.MinimapTexture;
            image_MapPreview.color = Color.white;
        }
        else
        {
            image_MapPreview.texture = MapDataLoader.NotFoundTexture;
            image_MapPreview.color = Color.white;
        }
    }


}
