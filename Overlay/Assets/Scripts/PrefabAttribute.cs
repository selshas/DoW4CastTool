using System;
using UnityEngine;

public class PrefabAttribute : Attribute
{
    public readonly string PrefabPath;

    public PrefabAttribute(string prefabPath)
    {
        PrefabPath = prefabPath;
    }

    public T GetAsset<T>(AssetContainer containerType = AssetContainer.Resource, params string[] label) where T : UnityEngine.Object
        => Resources.Load<T>(PrefabPath);
}