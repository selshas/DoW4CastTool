using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;
using System.Collections.Generic;

[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(GraphicRaycaster))]
public partial class PopupManager : GlobalSingletonBehaviour<PopupManager>
{
    private readonly Dictionary<int, PopupLayer> popupLayers = new Dictionary<int, PopupLayer>();

    private Dictionary<Type, GameObject> prefabCache = new Dictionary<Type, GameObject>();
    private Dictionary<CanvasGroup, bool> cachedInteractableState = new Dictionary<CanvasGroup, bool>();

    [SerializeField] private Transform PopupLayerContainer;
    private Veil veil;
    private RaycastBlocker raycastBlocker;

    public bool IsProcessing
        => popupLayers.Any(x => x.Value.IsProcessing);

    private readonly SortedSet<int> inputBlockingLayerIds = new SortedSet<int>();
    private readonly SortedSet<int> veilingLayerIds = new SortedSet<int>();

    public bool IsBlockingInput
        => (inputBlockingLayerIds.Count > 0);

    public Color VeilColor = new Color(0, 0, 0, 0.5f);

    protected override void OnInitialize()
    {
        CreateRaycastBlockerObject();
        CreateVeilObject();
    }

    private RaycastBlocker CreateRaycastBlockerObject()
    {
        var blockerObject = new GameObject("RaycastBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(RaycastBlocker));
        raycastBlocker = blockerObject.GetComponent<RaycastBlocker>();

        return raycastBlocker;
    }

    private Veil CreateVeilObject()
    {
        var veilObject = new GameObject("Veil", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(Veil));
        veil = veilObject.GetComponent<Veil>();

        return veil;
    }

    private PopupLayer CreateLayer(int layerId)
    {
        if (Instance.popupLayers.ContainsKey(layerId))
            throw new ArgumentException($"[{nameof(PopupManager)}] Layer '{layerId}' already exists.");

        var popupLayer = new PopupLayer(layerId);
        Instance.popupLayers.Add(layerId, popupLayer);
        RearrangeLayerObjects();

        return popupLayer;
    }

    private T CreatePopupInstance<T>(int layerId) where T : Popup
    {
        if (!prefabCache.TryGetValue(typeof(T), out var prefab))
        {
            var prefabAttr = typeof(T).GetCustomAttribute<PrefabAttribute>();
            if (prefabAttr == null)
                throw new InvalidOperationException($"Popup '{typeof(T).Name}' requires [Prefab()] attribute.");

            var prefabPath = prefabAttr.PrefabPath;
            prefab = Resources.Load<GameObject>(prefabPath);
            if (prefab == null)
                throw new MissingReferenceException($"Prefab '{prefabPath}' doesn't exist.");

            prefab.SetActive(false);

            prefabCache.Add(typeof(T), prefab);
        }

        var popupLayer = popupLayers[layerId];
        var popupObj = Instantiate(prefab, popupLayer.RectTransform);
        var popup = popupObj.GetComponent<T>();

        return popup;
    }

    /// <summary>
    /// Push a popup on the visible stack. New popup will replace current visible popup, 
    /// </summary>
    public T OverrideCurrentPopup<T>(int layerId, PopupConfiguration config = null) where T : Popup
    {
        if (!popupLayers.TryGetValue(layerId, out var popupLayer))
            popupLayer = CreateLayer(layerId);

        return popupLayer.OverrideCurrentPopup<T>(config);
    }

    /// <summary>
    /// Reserve a popup into the queue. Enqueued popup will showup in FIFO.
    /// </summary>
    public T ShowPopup<T>(int layerId, PopupConfiguration config = null) where T : Popup
    {
        if (!popupLayers.TryGetValue(layerId, out var popupLayer))
            popupLayer = CreateLayer(layerId);

        return popupLayer.ShowPopup<T>(config);
    }

    public void ClearAll()
    {
        foreach (var popupLayer in popupLayers.Values)
            popupLayer.ClearAll();
    }

    public void ClearReservedPopups(int layerId)
    { 
        var popupLayer = popupLayers[layerId];
        popupLayer.ClearReservedPopups();
    }

    private void RearrangeLayerObjects()
    {
        var sortedLayers = popupLayers.OrderBy(x => x.Key).Select(x => x.Value).ToArray();
        for (var i = 0; i < sortedLayers.Length; i++)
            sortedLayers[i].RectTransform.SetAsLastSibling();

        raycastBlocker.UpdateSiblingIndex();
        veil.UpdateSiblingIndex();
    }

    private void CacheCanvasInteractableState()
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (!canvas.isRootCanvas)
                continue;

            if (!canvas.TryGetComponent<CanvasGroup>(out var canvasGroup))
                continue;

            cachedInteractableState.TryAdd(canvasGroup, canvasGroup.interactable);
        }
    }

    private void DisableCanvasInteraction()
    {
        CacheCanvasInteractableState();

        foreach (var cache in cachedInteractableState)
        {
            var canvasGroup = cache.Key;
            canvasGroup.interactable = false;
        }
    }

    private void RestoreCanvasInteraction()
    {
        raycastBlocker.gameObject.SetActive(false);

        foreach (var cache in cachedInteractableState)
        {
            var canvasGroup = cache.Key;
            if (canvasGroup == null)
                continue;

            var state = cache.Value;

            canvasGroup.interactable = state;
        }

        cachedInteractableState.Clear();
    }

    private void UpdateLayerInteractableState()
    {
        // all popup layers become interactable if no layer is blocking.
        if (inputBlockingLayerIds.Count == 0)
        {
            foreach (var popupLayer in popupLayers.Values)
                popupLayer.CanvasGroup.interactable = true;

            return;
        }
        // Block all layers below the peak blocking popup. while the blocking layer and the above remains interactable.
        else
        {
            var blockingLayerId = inputBlockingLayerIds.Max;
            foreach (var popupLayer in popupLayers.Values)
                popupLayer.CanvasGroup.interactable = (popupLayer.LayerId >= blockingLayerId);
        }
    }

    private void OnDisable()
    {
        ClearAll();
    }

}
