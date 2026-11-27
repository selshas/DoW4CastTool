using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public partial class PopupManager
{
    private class PopupLayer
    {
        public readonly int LayerId = -1;

        public RectTransform RectTransform { get; private set; }
        public CanvasGroup CanvasGroup { get; private set; }

        private readonly List<Popup> reservingQueue = new List<Popup>();
        private Coroutine coroutine = null;

        public bool IsProcessing
            => (coroutine != null);

        public Popup CurrentPopup = null;

        public bool IsBlockingInput
            => Instance.inputBlockingLayerIds.Contains(LayerId);

        private Dictionary<Type, Popup> PopupPools = new Dictionary<Type, Popup>();

        public PopupLayer(int layerId)
        {
            LayerId = layerId;

            var layerRoot = Instance.PopupLayerContainer;
            var gameObject = new GameObject(layerId.ToString(), typeof(RectTransform), typeof(CanvasGroup));

            RectTransform = gameObject.GetComponent<RectTransform>();
            RectTransform.SetParent(layerRoot, false);
            RectTransform.anchorMin = new Vector2(0, 0);
            RectTransform.anchorMax = new Vector2(1.0f, 1.0f);
            RectTransform.offsetMin = new Vector2(0, 0);
            RectTransform.offsetMax = new Vector2(0, 0);

            CanvasGroup = gameObject.GetComponent<CanvasGroup>();
        }

        /// <summary>
        /// Push a popup on the visible stack. New popup will replace current visible popup, 
        /// </summary>
        public T OverrideCurrentPopup<T>(PopupConfiguration config = null) where T : Popup
        {
            // Retrieve current popup back to the queue.
            if (IsProcessing && CurrentPopup != null)
            {
                reservingQueue.Insert(0, CurrentPopup);
                CurrentPopup.Close(false);
            }

            config ??= PopupConfiguration.Default;

            if (!PopupPools.TryGetValue(typeof(T), out var popup))
                popup = Instance.CreatePopupInstance<T>(LayerId);
            
            popup.LayerId = LayerId;
            popup.Config = config;
            popup.ApplyPopupConfig();

            reservingQueue.Insert(0, popup);

            if (CurrentPopup != null)
                Instance.StopCoroutine(coroutine);

            coroutine = Instance.StartCoroutine(Process());

            return (T)popup;
        }

        /// <summary>
        /// Reserve a popup into the queue. Enqueued popup will showup in FIFO.
        /// </summary>
        public T ShowPopup<T>(PopupConfiguration config = null) where T : Popup
        {
            config ??= PopupConfiguration.Default;

            var popup = Instance.CreatePopupInstance<T>(LayerId);
            if (popup == null)
                throw new NullReferenceException("Failed to create popup instance.");

            popup.LayerId = LayerId;
            popup.Config = config;
            popup.ApplyPopupConfig();

            reservingQueue.Add(popup);

            if (!IsProcessing)
                coroutine = Instance.StartCoroutine(Process());
            
            return popup;
        }

        /// <summary>
        /// Clear all popups including current/reserved.
        /// </summary>
        public void ClearAll()
        {
            Instance.veilingLayerIds.Remove(LayerId);
            if (Instance.veilingLayerIds.Count == 0)
            {
                Instance.veil.gameObject.SetActive(false);
                if (Instance.veil.gameObject.activeInHierarchy)
                    Instance.veil.transform.SetAsLastSibling();
            }

            Instance.inputBlockingLayerIds.Remove(LayerId);
            if (Instance.inputBlockingLayerIds.Count == 0)
            {
                Instance.raycastBlocker.gameObject.SetActive(false);
                if (Instance.veil.gameObject.activeInHierarchy)
                    Instance.raycastBlocker.transform.SetAsLastSibling();
                Instance.RestoreCanvasInteraction();
            }

            if (coroutine != null)
            {
                Instance.StopCoroutine(coroutine);
                coroutine = null;
            }

            if (CurrentPopup != null)
            {
                Destroy(CurrentPopup.gameObject);
                CurrentPopup = null;
            }

            ClearReservedPopups();

            return;
        }

        /// <summary>
        /// Clear reserved popups.
        /// </summary>
        public void ClearReservedPopups()
        {
            foreach (var popup in reservingQueue)
                Destroy(popup.gameObject);

            reservingQueue.Clear();

            return;
        }

        private IEnumerator Process()
        {
            // Loop until the reserving queue is empty.
            while (reservingQueue.Count > 0)
            {
                // Dequeue
                CurrentPopup = reservingQueue[0];
                reservingQueue.RemoveAt(0);

                if (CurrentPopup == null)
                    continue;

                // Stand by the next popup
                CurrentPopup.Lifetime = CurrentPopup.Config.Lifetime;

                // Manages the layer's blocking state.
                if (CurrentPopup.Config.UsingBlocker)
                {
                    Instance.inputBlockingLayerIds.Add(LayerId);

                    if (Instance.inputBlockingLayerIds.Count == 1)
                        Instance.DisableCanvasInteraction();
                }
                else
                {
                    Instance.inputBlockingLayerIds.Remove(LayerId);
                }

                // Manages the layer's veiling state.
                if (CurrentPopup.Config.Veiling)
                {
                    Instance.veilingLayerIds.Add(LayerId);

                    if (Instance.veilingLayerIds.Count == 1)
                        Instance.veil.Appear();
                }
                else
                {
                    Instance.veilingLayerIds.Remove(LayerId);
                }

                Instance.UpdateLayerInteractableState();
                Instance.raycastBlocker.UpdateSiblingIndex();
                Instance.veil.UpdateSiblingIndex();

                // Execute Opening event
                CurrentPopup.gameObject.SetActive(true);
                CurrentPopup.Open();
                while (CurrentPopup.State != Popup.PopupState.Opened)
                {
                    yield return null;
                    continue;
                }

                // Wait until the popup has been destroyed or closed.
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


            // After all reserved popups have been closed 

            Instance.inputBlockingLayerIds.Remove(LayerId);
            Instance.veilingLayerIds.Remove(LayerId);

            if (Instance.inputBlockingLayerIds.Count == 0)
                Instance.RestoreCanvasInteraction();
            else
                Instance.raycastBlocker.UpdateSiblingIndex();

            if (Instance.veilingLayerIds.Count == 0)
                Instance.veil.Disappear();
            else
                Instance.veil.UpdateSiblingIndex();

            Instance.UpdateLayerInteractableState();

            coroutine = null;

            yield break;
        }
    }

}
