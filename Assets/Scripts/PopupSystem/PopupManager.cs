using System;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(GraphicRaycaster))]
public partial class PopupManager : GlobalSingletonBehaviour<PopupManager>
{
    private Canvas canvas;

    private List<Popup> reservingQueue = new List<Popup>();

    private Dictionary<Type, GameObject> prefabCache = new Dictionary<Type, GameObject>();

    private Coroutine coroutine = null;

    [SerializeField] private GameObject InputBlocker;
    [SerializeField] private Transform PopupContainer;

    [HideInInspector] public Popup CurrentPopup = null;

    public bool IsProcessing
        => (coroutine != null);

    protected override void OnInitialize()
    {
        canvas = GetComponent<Canvas>();
    }

    private T GetPopupInstance<T>() where T : Popup
    {
        if (!prefabCache.TryGetValue(typeof(T), out var prefab))
        {
            var prefabPath = typeof(T).GetCustomAttribute<PrefabAttribute>().PrefabPath;
            prefab = Resources.Load<GameObject>(prefabPath);
            prefab.SetActive(false);

            prefabCache.Add(typeof(T), prefab);
        }

        var popupObj = Instantiate(prefab, PopupContainer);
        var popup = popupObj.GetComponent<T>();

        return popup;
    }

    /// <summary>
    /// Push a popup on the visible stack. New popup will replace current visible popup, 
    /// </summary>
    public void OverrideCurrentPopup<T>(PopupConfiguration config = null) where T : Popup
    {
        // Retrieve current popup back to the queue.
        if (IsProcessing && CurrentPopup != null)
        {
            reservingQueue.Insert(0, CurrentPopup);
            CurrentPopup.Close();
        }

        config ??= PopupConfiguration.Default;
        
        var popup = GetPopupInstance<T>();
        popup.Config = config;
        popup.OnInitialize();
        reservingQueue.Insert(0, popup);

        if (CurrentPopup != null)
            StopCoroutine(coroutine);

        coroutine = StartCoroutine(Process());
    }

    /// <summary>
    /// Reserve a popup into the queue. Enqueued popup will showup in FIFO.
    /// </summary>
    public void ShowPopup<T>(PopupConfiguration config = null) where T : Popup
    {
        config ??= PopupConfiguration.Default;

        var popup = GetPopupInstance<T>();
        popup.Config = config;
        popup.OnInitialize();

        reservingQueue.Add(popup);

        if (IsProcessing)
            return;

        coroutine = StartCoroutine(Process());
    }

    public void ClearAll()
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
            coroutine = null;
        }

        if (CurrentPopup != null)
        {
            Destroy(CurrentPopup.gameObject);
            CurrentPopup = null;
        }

        ClearReservedPopups();
    }

    public void ClearReservedPopups()
    { 
        foreach (var popup in reservingQueue)
            Destroy(popup.gameObject);
            
        reservingQueue.Clear();
    }

    private IEnumerator Process()
    {
        // Loop until the reserving queue is empty.
        while (reservingQueue.Count > 0)
        {
            // Dequeue
            CurrentPopup = reservingQueue[0];
            reservingQueue.RemoveAt(0);

            // Stand by the next popup
            CurrentPopup.Lifetime = CurrentPopup.Config.Lifetime;
            
            SetInputBlockingState(CurrentPopup.Config.UsingBlocker);

            // Execute Opening event
            CurrentPopup.gameObject.SetActive(true);
            CurrentPopup.Open();
            while (CurrentPopup.State != Popup.PopupState.Opened)
            {
                yield return null;
                continue;
            }

            // Wait until the popup has been closed.
            while (CurrentPopup != null && CurrentPopup.State != Popup.PopupState.Closed)
            {
                // When Lifetime is infinite
                if (CurrentPopup.Lifetime == float.PositiveInfinity)
                {
                    yield return null; // Loop forever until the popup is manually closed.
                    continue;
                }

                // When Lifetime is finite
                else if (CurrentPopup.Lifetime > 0.0f)
                {
                    yield return null;

                    CurrentPopup.Lifetime -= Time.deltaTime;
                    continue;
                }
                
                // Lifetime ended
                if (CurrentPopup.State == Popup.PopupState.Opened)
                    CurrentPopup.Close(); // The manager automatically close current popup.
            }
        }

        SetInputBlockingState(false);
        coroutine = null;
    }

    private void SetInputBlockingState(bool blocking)
    {
        if (InputBlocker == null)
            return;

        InputBlocker?.SetActive(blocking);

        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (var canvas in canvases)
        {
            if (!canvas.isRootCanvas || !canvas.isActiveAndEnabled)
                continue;

            if (canvas == this.canvas)
                continue;

            if (!canvas.TryGetComponent<CanvasGroup>(out var canvasGroup))
                continue;

            canvasGroup.interactable = !blocking;
        }
    }

    private void OnDisable()
    {
        ClearAll();
    }

}
