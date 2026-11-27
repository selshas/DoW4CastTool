using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Caches value from selected components through hierarchy with given root.
/// </summary>
/// <typeparam name="T">MonoBehaviour component to be found</typeparam>
/// <typeparam name="V">Type of value</typeparam>
public class ComponentValueCache<T, V> where T : MonoBehaviour
{
    public delegate V ValueSelection(T component);
    public delegate void ValueRestoration(T component, V value);

    protected Dictionary<T, V> cache = new Dictionary<T, V>();

    public ValueSelection OnCache;
    public ValueRestoration OnRestore;

    private GameObject root;

    public ComponentValueCache(GameObject root)
    {
        this.root = root;
    }

    public ComponentValueCache(GameObject root, ValueSelection onValueSelect, ValueRestoration onValueRestore)
    {
        this.root = root;
        this.OnCache = onValueSelect;
        this.OnRestore = onValueRestore;
    }

    protected List<T> GetComponentList()
    {
        var components = new List<T>();
        var rootComponent = root.GetComponent<T>();
        if (rootComponent != null)
            components.Add(rootComponent);

        root.GetComponentsInChildren(includeInactive: true, components);

        return components;
    }

    public virtual void Cache()
        => Cache(OnCache);

    public virtual void Cache(ValueSelection func)
    {
        Restore();
        var components = GetComponentList();

        foreach (var component in components)
            cache.Add(component, func(component));
    }

    public virtual void Restore()
        => Restore(OnRestore);

    public virtual void Restore(ValueRestoration func)
    {
        foreach (var cachedData in cache)
        {
            if (cachedData.Key == null)
                continue;

            func(cachedData.Key, cachedData.Value);
        }

        cache.Clear();
    }

    public virtual void SetState(bool cached)
    {
        if (cached)
            Cache();
        else
            Restore();
    }

}