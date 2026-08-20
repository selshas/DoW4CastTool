using UnityEngine;

/// <summary>
/// Abstract base for singleton MonoBehaviours that lives with scene lifetime.
/// Duplicates self-destruct in Awake. OnDestroy cleanup only runs for the true Instance.
/// </summary>
public abstract class SingletonBehaviour<T> : MonoBehaviour where T : SingletonBehaviour<T>
{
    private static T instance;
    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<T>(FindObjectsInactive.Include);
                if (instance == null)
                    throw new MissingReferenceException($"SingletonBehaviour '{typeof(T).Name}' doesn't have a reference in the current scene.");

                instance.OnInitialize();
            }

            return instance;
        }
    }

    /// <summary>
    /// Sets up the singleton instance with DontDestroyOnLoad. Duplicates are destroyed immediately.
    /// </summary>
    protected virtual void Awake()
    {
        if (instance == this)
            return;

        if (instance != null)
        {
            Debug.LogWarning($"Singleton '{typeof(T).Name}' already exists. Destroy new comer");

            Destroy(gameObject);
            return;
        }

        instance = (T)this;

        OnInitialize();
    }

    /// <summary>
    /// Runs cleanup only when the singleton Instance is being destroyed, not duplicates.
    /// </summary>
    protected void OnDestroy()
    {
        if (Instance != this)
            return;

        instance = null;
        OnDispose();
    }

    /// <summary>
    /// Called at Awake() once after the singleton is established. Override for subclass-specific initialization.
    /// </summary>
    protected virtual void OnInitialize() { }

    /// <summary>
    /// Called when the singleton Instance is destroyed. Override for subclass-specific cleanup.
    /// </summary>
    protected virtual void OnDispose() { }
}
