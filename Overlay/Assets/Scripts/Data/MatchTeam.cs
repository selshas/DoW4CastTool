using System.Collections.Generic;
using UnityEngine;

public class MatchTeam
{
    public string Name;
    public Color Color;
    public int Score;

    public List<int> PlayerIndices = new List<int>();

    public MatchTeam Clone()
    {
        var clone = new MatchTeam() 
        {
            Name = this.Name,
            Color = this.Color,
            Score = this.Score,
            PlayerIndices = new List<int>(this.PlayerIndices.Count),
        };

        for (int i = 0; i < this.PlayerIndices.Count; i++)
            clone.PlayerIndices.Add(PlayerIndices[i]);

        return clone;
    }

}