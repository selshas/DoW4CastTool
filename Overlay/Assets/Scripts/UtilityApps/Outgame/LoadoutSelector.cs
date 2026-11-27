using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(ToggleGroup))]
public abstract class LoadoutSelector<T> : MonoBehaviour
{
    protected RectTransform opener;
    protected MatchPlayer playerData;

    protected RectTransform rectTransform;
    protected ToggleGroup toggleGroup;
    protected UIItemList<T> itemList;

    public UnityEvent OnOpened;
    public UnityEvent OnClosed;
    public UnityEvent<T> OnSelectionChanged = new UnityEvent<T>();
    private UnityAction<T> onSelectionChanged_inline;

    public void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        toggleGroup = GetComponent<ToggleGroup>();
    }

    public void LoadData(IList<T> dataSet)
    {
        if (itemList != null)
            itemList.Clear();

        itemList = new UIItemList<T>(transform, dataSet, OnOptionLoaded);
    }
    
    public void Open(MatchPlayer playerData)
    {
        if (gameObject.activeInHierarchy)
            return;

        this.playerData = playerData;

        var dataSet = CollectData();
        LoadData(dataSet);

        gameObject.SetActive(true);
 
        OnOpened.Invoke();
    }

    public void Open(MatchPlayer playerData, UnityAction<T> onSelectionChanged)
    {
        if (gameObject.activeInHierarchy)
            return;

        Open(playerData);
        onSelectionChanged_inline = onSelectionChanged;
        OnSelectionChanged.AddListener(onSelectionChanged_inline);
    }

    /// <summary>
    /// Hides the selector.
    /// </summary>
    public void Close()
    {
        gameObject.SetActive(false);
        if (onSelectionChanged_inline != null)
            OnSelectionChanged.RemoveListener(onSelectionChanged_inline);

        onSelectionChanged_inline = null;

        OnClosed.Invoke();
    }

    public void AttachTo(RectTransform targetTransform)
    {
        opener = targetTransform;

        var cornerBuffer = new Vector3[4];
        targetTransform.GetWorldCorners(cornerBuffer);

        var anchorPos = cornerBuffer[0];
        anchorPos.z = 0;

        rectTransform.position = anchorPos;
    }

    /// <summary>
    /// Closes the selector when the user clicks outside its hierarchy.
    /// </summary>
    private void Update()
    {
        if (opener == null)
            return;

        var scrolls = opener.GetComponentsInParent<ScrollRect>();
        var isScrolling = scrolls.Any(x => x.velocity.x != 0 || x.velocity.y != 0);
        if (isScrolling)
        {
            Close();
            return;
        }

        if (!Mouse.current.leftButton.wasReleasedThisFrame)
            return;

        if (UIRaycastTracker.Instance.IsHit(opener.transform))
            return;

        if (UIRaycastTracker.Instance.IsHit(transform))
            return;

        Close();
    }

    protected abstract IList<T> CollectData();
    protected abstract void OnOptionLoaded(Transform child, T data, int index);
}