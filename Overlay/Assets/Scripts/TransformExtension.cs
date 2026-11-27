using UnityEngine;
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

        return;
    }

    public static void ResetPosition(this Transform self)
    { 
        self.localPosition = Vector3.zero;

        return;
    }

    public static void ResetScale(this Transform self)
    {
        self.localScale = Vector3.one;

        return;
    }

    public static void ResetRotation(this Transform self)
    {
        self.rotation = Quaternion.identity;

        return;
    }

    public static void ResetTransform(this Transform self)
    {
        self.ResetPosition();
        self.ResetScale();
        self.ResetRotation();

        return;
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

        return;
    }

    public static void MakeFit(this RectTransform self, RectTransform target)
    {
        // Guarantees that right content size at arbitrary moment.
        LayoutRebuilder.ForceRebuildLayoutImmediate(target);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)target.parent);

        self.SetParent(target, false);
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, target.rect.width);
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, target.rect.height);

        var targetSize = new Vector2(target.rect.width, target.rect.height);
        var anchorOffest = targetSize * self.anchorMin;
        var pivotOffest = targetSize * self.pivot;
        self.anchoredPosition = (pivotOffest - anchorOffest);

        LayoutRebuilder.ForceRebuildLayoutImmediate(self);
        
        return;
    }

}