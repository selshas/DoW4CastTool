using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

[DefaultExecutionOrder(-200)]
public class TournamentDataLoader : GlobalSingletonBehaviour<TournamentDataLoader>
{
    public static readonly string ROOTPATH = Path.Combine(Application.streamingAssetsPath, "Tournament");
    public readonly Dictionary<int, Tournament.Group> Groups = new Dictionary<int, Tournament.Group>();

    protected override void OnInitialize()
    {
        LoadGroups();

        return;
    }

    public void LoadGroups()
    {
        var filePathes = Directory.GetFiles(ROOTPATH, "*.json");
        foreach (var filePath in filePathes)
        {
            var json = File.ReadAllText(filePath);
            var groupData = JsonConvert.DeserializeObject<Tournament.Group>(json);
            if (Groups.ContainsKey(groupData.Id))
                continue;

            Groups.Add(groupData.Id, groupData);
        }

        return;
    }

    public void SaveGroup(Tournament.Group groupData)
    {
        var filename = $"{groupData.Id}.json";
        var path = Path.Combine(ROOTPATH, filename);
        var json = JsonConvert.SerializeObject(groupData);
        Directory.CreateDirectory(ROOTPATH);
        File.WriteAllText(path, json, new System.Text.UTF8Encoding(false));

        return;
    }

    public void SaveGroups()
    {
        foreach (var groupData in Groups.Values)
            SaveGroup(groupData);

        return;
    }

    public void DeleteGroup(int id)
    {
        if (!Groups.Keys.Contains(id))
            return;

        var filename = $"{id}.json";
        var path = Path.Combine(ROOTPATH, filename);
        if (!File.Exists(path))
            return;

        File.Delete(path);
        Groups.Remove(id);

        return;
    }

}
