[System.Flags]
public enum MatchMode : int
{
    None = 0,
    OneOnOne     = 0b00001,  // 1v1
    TwoOnTwo     = 0b00010,  // 2v2
    ThreeOnThree = 0b00100,  // 3v3
    FourOnFour   = 0b01000,  // 3v3
    NvM          = 0b01111,  // NvN
    
    FreeForAll   = 0b10000,  // FFA

    Free         = 0b11111,  // Free Team Composition
}
