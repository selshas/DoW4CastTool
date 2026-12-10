using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DoW4CastTool.Mod;

/// <summary>
/// A list of UI items cloned from a prototype: its container's first child, kept hidden. The container's other children are removed.
/// </summary>
public class UIItemList<T>
{
    private readonly Func<T> createItem;
    private readonly Func<T, GameObject> getObject;

    private readonly List<T> items = new List<T>();

    public UIItemList(GameObject prototype, Func<T> createItem, Func<T, GameObject> getObject)
    {
        this.createItem = createItem;
        this.getObject = getObject;

        prototype.SetActive(false);

        var container = prototype.transform.parent;
        for (var i = 1; i < container.childCount; i++)
        {
            var child = container.GetChild(i).gameObject;
            child.SetActive(false);
            Object.Destroy(child);
        }

        return;
    }

    /// <summary>
    /// Shows an item per data: the existing ones are reused, the missing ones created, the rest hidden.
    /// </summary>
    public void Show<TData>(IReadOnlyList<TData> datas, Action<T, TData, int> bind)
    {
        while (items.Count < datas.Count)
            items.Add(createItem());

        for (var i = 0; i < items.Count; i++)
        {
            getObject(items[i]).SetActive(i < datas.Count);
            if (i < datas.Count)
                bind(items[i], datas[i], i);
        }

        return;
    }
}

/// <summary>
/// Creates the item lists.
/// </summary>
public static class UIItemList
{
    /// <summary>
    /// Creates a list of elements, cloned from the prototype element.
    /// </summary>
    public static UIItemList<T> Create<T>(T prototype) where T : UIElement
        => new UIItemList<T>(prototype.GameObject, () => prototype.Binder.Clone(prototype), element => element.GameObject);

    /// <summary>
    /// Creates a list of objects, cloned from the prototype object.
    /// </summary>
    public static UIItemList<GameObject> Create(GameObject prototype)
        => new UIItemList<GameObject>(prototype, () => Object.Instantiate(prototype, prototype.transform.parent, false), item => item);
}
