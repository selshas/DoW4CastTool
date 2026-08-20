using UnityEngine;
using Newtonsoft.Json;
using System.IO;
using System.Collections.Generic;
using System;
using Newtonsoft.Json.Linq;

public class MatchDataPresetLoader : GlobalSingletonBehaviour<MatchDataPresetLoader>
{
    private class JsonConverter_Color : JsonConverter<Color>
    {
        public override Color ReadJson(JsonReader reader, Type objectType, Color existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            var loader = JObject.Load(reader);
            return new Color()
            {
                r = (int)loader.GetValue("r"),
                g = (int)loader.GetValue("g"),
                b = (int)loader.GetValue("b"),
            };
        }

        public override void WriteJson(JsonWriter writer, Color value, JsonSerializer serializer)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("r");
            writer.WriteValue(value.r);
            writer.WritePropertyName("g");
            writer.WriteValue(value.g);
            writer.WritePropertyName("b");
            writer.WriteValue(value.b);
            writer.WriteEndObject();
        }
    }

    private static readonly string FilePath = Path.Combine(Application.streamingAssetsPath, "MatchDataPresets.json");

    public List<MatchData> Presets = new List<MatchData>();

    public static JsonSerializerSettings SerializerSettings = new JsonSerializerSettings();

    protected override void OnInitialize()
    {
        LoadAll();

        var jsonConverter_color = new JsonConverter_Color();
        SerializerSettings.Converters.Add(jsonConverter_color);

        return;
    }

    private void LoadAll()
    {
        if (!File.Exists(FilePath))
        {
            Debug.Log($"[{nameof(MatchDataPresetLoader)}] No stored preset exists. Create default setup.");

            var defaultMatchData = CreateDefaultPresetData();
            Presets.Add(defaultMatchData);

            return;
        }

        var json = File.ReadAllText(FilePath);
        Presets = JsonConvert.DeserializeObject<List<MatchData>>(json, SerializerSettings);
        Debug.Log($"[{nameof(MatchDataPresetLoader)}] {Presets.Count} presets have successfully been loaded.");

        return;
    }

    public void SaveAll()
    {
        var json = JsonConvert.SerializeObject(Presets, Formatting.None, SerializerSettings);
        File.WriteAllText(FilePath, json);

        return;
    }

    public void Add(MatchData matchData)
    {
        var index = Presets.Count;
        Presets.Add(matchData);

        return;
    }

    public void Remove(int presetIndex)
    {
        Presets.RemoveAt(presetIndex);

        return;
    }

    public MatchData CreateDefaultPresetData()
    {
        var randomMapData = MapDataLoader.Instance.GetRandomMap(new MapDataLoader.FilterCondition() 
        {
            MatchMode = MatchMode.OneOnOne,
            PlayerCount = 2,
        });

        var randomFactionName1 = FactionDataLoader.Instance.GetRandomFactionName();
        var randomHeroName1 = FactionDataLoader.Instance.GetRandomHeroName(randomFactionName1);

        var randomFactionName2 = FactionDataLoader.Instance.GetRandomFactionName();
        var randomHeroName2 = FactionDataLoader.Instance.GetRandomHeroName(randomFactionName2);

        var matchData = new MatchData()
        {
            Title = "1v1 Ä£¼±Àü",
            MatchMode = MatchMode.OneOnOne,
            MapName = randomMapData.Name,
            Players = new List<MatchPlayer>()
            {
                new MatchPlayer()
                {
                    PlayerIndex = 0,
                    Name = "Player 1",
                    TeamIndex = 0,
                    FactionName = randomFactionName1,
                    HeroName = randomHeroName1
                },
                new MatchPlayer()
                {
                    PlayerIndex = 1,
                    Name = "Player 2",
                    TeamIndex = 1,
                    FactionName = randomFactionName1,
                    HeroName = randomHeroName1
                },
            },
            Teams = new List<MatchTeam>()
            {
                new MatchTeam()
                {
                    Name = "",
                    Color = Color.red,
                    Score = 0,
                    PlayerIndices = new List<int>() { 0 },
                },
                new MatchTeam()
                {
                    Name = "",
                    Color = Color.blue,
                    Score = 0,
                    PlayerIndices = new List<int>() { 1 },
                },
            }
        };

        return matchData;
    }

    public MatchData GetPreset(int index)
        => Presets[index];

}