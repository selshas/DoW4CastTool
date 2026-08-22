using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base class for scene-level app controllers that manage UtilityApp toggling via index-paired Toggles.
/// </summary>
public abstract class AppController : UtilityAppBase
{
    [SerializeField] protected RectTransform appsRoot;
    [SerializeField] protected UtilityAppBase[] apps;
    [SerializeField] protected RectTransform appTogglesRoot;

    public bool AllowAllOff = true;

    private Toggle[] toggles;

    /// <summary>
    /// Caches Toggle components from appToggleContainer children and wires onValueChanged by index.
    /// </summary>
    protected void InitializeToggles()
    {
        toggles = appTogglesRoot.GetComponentsInChildren<Toggle>(true);

        for (var i = 0; i < apps.Length; i++)
        {
            toggles[i].SetIsOnWithoutNotify(apps[i].gameObject.activeSelf);
            var index = i;
            toggles[i].onValueChanged.AddListener((active) => SetAppActive(index, active));
        }

        return;
    }

    /// <summary>
    /// Sets the app at the given index active or inactive, syncing its toggle and enforcing exclusion groups.
    /// </summary>
    public void SetAppActive(int index, bool active)
    {
        if (!active && !AllowAllOff)
        {
            var hasOtherActive = false;
            for (var i = 0; i < apps.Length; i++)
            {
                if (i != index && apps[i].gameObject.activeSelf)
                {
                    hasOtherActive = true;
                    break;
                }
            }

            if (!hasOtherActive)
            {
                toggles[index].SetIsOnWithoutNotify(true);
                return;
            }
        }

        apps[index].gameObject.SetActive(active);
        toggles[index].SetIsOnWithoutNotify(active);

        if (active && apps[index].ExclusionGroup >= 0)
        {
            var group = apps[index].ExclusionGroup;
            for (var i = 0; i < apps.Length; i++)
            {
                if ((i != index) && (apps[i].ExclusionGroup == group))
                {
                    apps[i].gameObject.SetActive(false);
                    toggles[i].SetIsOnWithoutNotify(false);
                }
            }
        }

        return;
    }

    /// <summary>
    /// Sets the first app matching type T active or inactive.
    /// </summary>
    public void SetAppActive<T>(bool active) where T : UtilityAppBase
    {
        for (var i = 0; i < apps.Length; i++)
        {
            if (apps[i] is T)
            {
                SetAppActive(i, active);
                return;
            }
        }

        return;
    }

    /// <summary>
    /// Toggles the first app matching type T.
    /// </summary>
    public void ToggleApp<T>() where T : UtilityAppBase
    {
        for (var i = 0; i < apps.Length; i++)
        {
            if (apps[i] is T)
            {
                SetAppActive(i, !apps[i].gameObject.activeSelf);
                return;
            }
        }

        return;
    }

    /// <summary>
    /// Returns the first app matching type T, or null if not found.
    /// </summary>
    public T GetApp<T>() where T : UtilityAppBase
    {
        for (var i = 0; i < apps.Length; i++)
        {
            if (apps[i] is T result)
                return result;
        }

        return null;
    }

}