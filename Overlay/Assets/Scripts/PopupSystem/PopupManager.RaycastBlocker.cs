using UnityEngine;
using UnityEngine.UI;

public partial class PopupManager
{
    private class RaycastBlocker : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Image image;

        private void Awake()
        {
            transform.SetParent(Instance.PopupLayerContainer, false);

            rectTransform = GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector3.zero;
            rectTransform.anchorMax = Vector3.one;
            rectTransform.offsetMin = Vector3.zero;
            rectTransform.offsetMax = Vector3.zero;

            image = GetComponent<Image>();
            image.color = new Color(0,0,0,0);
            image.raycastTarget = true;

            gameObject.SetActive(false);
        }

        public void UpdateSiblingIndex()
        {
            transform.SetAsLastSibling();

            if (Instance.inputBlockingLayerIds.Count == 0)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            var blockingLayerId = Instance.inputBlockingLayerIds.Max;
            var blockingLayer = Instance.popupLayers[blockingLayerId];

            var blockingLayerIndex = blockingLayer.RectTransform.GetSiblingIndex();
            transform.SetSiblingIndex(blockingLayerIndex);
        }

    }

}
