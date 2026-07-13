using UnityEngine;

public static class TransformExtension
{
    public static void Clear(this Transform self)
    {
        for (int i = self.childCount - 1; i >= 0; i--)
        {
            var child = self.GetChild(i);
            Object.DestroyImmediate(child.gameObject);
        }
    }
}