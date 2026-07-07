using System;

public class PrefabAttribute : Attribute
{
    public string PrefabPath;

    public PrefabAttribute(string prefabPath)
    {
        PrefabPath = prefabPath;
    }
}
