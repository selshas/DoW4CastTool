public class MatchPlayer
{
    public int PlayerIndex;
    public int TeamIndex;

    public string Name;

    public string FactionName;
    public string HeroName;

    public int StartPosition; // Index of the map's start point (A = 0); -1 without one.
    public string Color; // Key of a player colour (PaletteDataLoader.GetColor).
}
