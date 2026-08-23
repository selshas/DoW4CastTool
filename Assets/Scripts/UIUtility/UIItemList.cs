using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UIItemList<T> : IEnumerable<GameObject>
{
    public delegate void BindHandler(Transform instance, T item, int index);

    private readonly Transform container;
    private readonly GameObject prototype;
    private readonly BindHandler onBind;

    private readonly List<GameObject> instances = new List<GameObject>();
    private List<T> boundDatas = new List<T>();

    public int Count => instances.Count;

    /// <summary>
    /// Creates a UIItemList with static items, no observation.
    /// </summary>
    public UIItemList(Transform container, IList<T> items, BindHandler onBind)
    {
        this.container = container;
        this.onBind = onBind;

        prototype = container.GetChild(0).gameObject;
        prototype.SetActive(false);

        DestroyInstances();

        if (items != null)
            UpdateItems(items);

        return;
    }

    /// <summary>
    /// Clears all instantiated UI elements and stops observing.
    /// </summary>
    public void Clear()
    {
        DestroyInstances();

        return;
    }

    /// <summary>
    /// Updates the list with a new dataset. Reuses existing instances, instantiates more if needed, and disables excess.
    /// </summary>
    public void UpdateItems(IList<T> items)
    {
        if (items == null)
            return;

        var newCount = items.Count;
        boundDatas = items.ToList();

        for (var i = instances.Count; i < newCount; i++)
            InstantiateItem(items[i], i);

        // Apply data for each item instance.
        for (var i = 0; i < newCount; i++)
        {
            instances[i].SetActive(true);
            onBind(instances[i].transform, items[i], i);
        }

        // Disable unused instances for future use.
        for (var i = newCount; i < instances.Count; i++)
            instances[i].SetActive(false);

        return;
    }

    /// <summary>
    /// Returns the Transform of the instantiated element at the given index.
    /// </summary>
    public Transform GetInstance(int index)
        => instances[index].transform;

    public T GetData(int index)
        => boundDatas[index];

    private void InstantiateItem(T item, int index)
    {
        var instanceObject = Object.Instantiate(prototype, container);
        instanceObject.SetActive(true);
        instances.Insert(index, instanceObject);

        return;
    }

    private void DestroyInstances()
    {
        // Remain prototype
        for (var i = (container.childCount - 1); i > 0; i--)
        {
            var child = container.GetChild(i).gameObject;
            child.SetActive(false);
            Object.Destroy(child);
        }

        instances.Clear();

        return;
    }

    public IEnumerator<GameObject> GetEnumerator()
    {
        return instances.GetRange(0, boundDatas.Count).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return instances.GetRange(0, boundDatas.Count).GetEnumerator();
    }
}
