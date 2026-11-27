public class MatchPlayer
{
    public int PlayerIndex;
    public int TeamIndex;
    
    public string Name;

    public string FactionName;
    public string HeroName;

    public MatchPlayer Clone()
    {
        var clone = new MatchPlayer()
        {
            PlayerIndex = this.PlayerIndex,
            TeamIndex = this.TeamIndex,
            Name = this.Name,
            FactionName = this.FactionName,
            HeroName = this.HeroName,
        };

        return clone;
    }

}