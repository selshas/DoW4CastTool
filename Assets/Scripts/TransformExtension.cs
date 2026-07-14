using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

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

    public static void ResetPosition(this Transform self)
    { 
        self.localPosition = Vector3.zero;
    }

    public static void ResetScale(this Transform self)
    {
        self.localScale = Vector3.one;
    }

    public static void ResetRotation(this Transform self)
    {
        self.rotation = Quaternion.identity;
    }

    public static void ResetTransform(this Transform self)
    {
        self.ResetPosition();
        self.ResetScale();
        self.ResetRotation();
    }

    public static void ForceLayoutUpdate(this RectTransform self, bool recursive = true)
    {
        if (recursive)
        {
            for (int i = 0; i < self.childCount; i++)
            { 
                var child = self.GetChild(i);
                if (!child.TryGetComponent<RectTransform>(out var childRectTransform))
                    continue;

                ForceLayoutUpdate(childRectTransform, recursive);
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(self);
    }
}