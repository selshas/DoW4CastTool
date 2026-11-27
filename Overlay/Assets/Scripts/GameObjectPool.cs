using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class GameObjectPool : MonoBehaviour
{
    private interface IPoolTracker
    {
        GameObjectPool pool { get; set; }
    }

    public class ActiveTracker : MonoBehaviour, IPoolTracker
    {
        private GameObjectPool pool;
        GameObjectPool IPoolTracker.pool { get => pool; set => pool = value; }

        public void Release()
        {
            pool.Release(gameObject);

            return;
        }

    }

    public string PoolName 
    {
        get => gameObject.name;
        set => gameObject.name = $"GameObjectPool_{value}";
    }

    private ObjectPool<GameObject> objectPool;
    private List<ActiveTracker> activeTrackers = new List<ActiveTracker>();

    private Func<GameObject> createFunc;
    private Action<GameObject> actionOnRelease;
    private Action<GameObject> actionOnGet;
    private Action<GameObject> actionOnDestroy;

    public static GameObjectPool Create(string name, Func<GameObject> createFunc, Action<GameObject> actionOnGet = null, Action<GameObject> actionOnRelease = null, Action<GameObject> actionOnDestroy = null, bool collectionCheck = true, int defaultCapacity = 10, int maxSize = 10000, bool isGlobal = false)
    {
        var gameObject = new GameObject();
        var pool = gameObject.AddComponent<GameObjectPool>();
        pool.PoolName = name;

        pool.createFunc = createFunc;
        pool.actionOnGet = actionOnGet;
        pool.actionOnDestroy = actionOnDestroy;

        pool.objectPool = new ObjectPool<GameObject>(
            pool.OnInstanceCreate,
            pool.OnInstancePull,
            pool.OnInstanceRelease,
            pool.OnInstanceDestroy,
            collectionCheck,
            defaultCapacity,
            maxSize
        );

        if (isGlobal)
            DontDestroyOnLoad(gameObject);

        SceneChanger.onSceneChange.AddListener(pool.OnSceneChange);

        return pool;
    }

    [Obsolete("Use GameObjectPool.Create() instead.", true)]
    private GameObjectPool() {}

    private GameObject OnInstanceCreate()
    {
        var instance = createFunc();
        instance.SetActive(true);

        var poolTracker = instance.AddComponent<ActiveTracker>();
        ((IPoolTracker)poolTracker).pool = this;

        return instance;
    }

    private void OnInstancePull(GameObject instance)
    {
        if (actionOnGet != null)
            actionOnGet(instance);

        instance.SetActive(true);

        return;
    }

    private void OnInstanceRelease(GameObject instance)
    {
        if (!instance.TryGetComponent<ActiveTracker>(out var tracker))
            throw new InvalidOperationException($"GameObject '{instance.name}' does not belong to the pool '{gameObject.name}'.");

        instance.transform.SetParent(transform, false);
        instance.SetActive(false);

        if (actionOnRelease != null)
            actionOnRelease(instance);

        activeTrackers.Remove(tracker);

        return;
    }

    private void OnInstanceDestroy(GameObject instance)
    {
        if (actionOnDestroy != null)
            actionOnDestroy(instance);

        DestroyImmediate(instance);

        return;
    }

    private void OnApplicationQuit()
    {
        Clear();

        return;
    }

    private void OnDisable()
    {
        if (isActiveAndEnabled)
            ReleaseAll();

        return;
    }

    private void OnDestroy()
    {
        Clear();

        SceneManager.activeSceneChanged -= OnSceneChange;

        return;
    }

    public virtual void OnSceneChange(Scene sceneSrc, Scene sceneDst)
    {
        ReleaseAll();

        return;
    }

    public GameObject Get(Transform parent = null, bool worldPositionStays = false)
    {
        var instance = objectPool.Get();
        var poolTracker = instance.GetComponent<ActiveTracker>();
        instance.transform.SetParent(parent, worldPositionStays);
        activeTrackers.Add(poolTracker);

        return instance;
    }

    public void Clear()
    {
        if (!isActiveAndEnabled)
            return;

        for (var i = activeTrackers.Count - 1; i >= 0; i--)
            DestroyImmediate(activeTrackers[i].gameObject);

        activeTrackers.Clear();
        objectPool.Clear();

        return;
    }

    public void Release(GameObject instance)
    {
        objectPool.Release(instance);

        return;
    }

    public void ReleaseAll()
    {
        for (var i = activeTrackers.Count - 1; i >= 0; i--)
        {
            var tracker = activeTrackers[i];
            tracker.Release();
        }

        activeTrackers.Clear();

        return;
    }

}