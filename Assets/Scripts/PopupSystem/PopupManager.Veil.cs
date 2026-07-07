using UnityEngine;
using UnityEngine.UI;

public partial class PopupManager
{
    private class Veil : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Image image;

        private bool transitioning = false;

        private void Awake()
        {
            transform.SetParent(Instance.PopupLayerContainer, false);

            rectTransform = GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector3.zero;
            rectTransform.anchorMax = Vector3.one;
            rectTransform.offsetMin = Vector3.zero;
            rectTransform.offsetMax = Vector3.zero;

            image = GetComponent<Image>();
            image.color = PopupManager.Instance.VeilColor;
            image.raycastTarget = false;

            gameObject.SetActive(false);
        }

        public void Appear()
        {
            gameObject.SetActive(true);
        }

        public void Disappear()
        {
            if (transitioning)
                return;

            gameObject.SetActive(false);
        }

        public void UpdateSiblingIndex()
        {
            transform.SetAsLastSibling();

            if (Instance.veilingLayerIds.Count == 0)
                return;

            var veilingLayerId = Instance.veilingLayerIds.Max;
            var veilingLayer = Instance.popupLayers[veilingLayerId];
            
            var veilingLayerIndex = veilingLayer.RectTransform.GetSiblingIndex();
            var siblingIndex = transform.GetSiblingIndex();
            transform.SetSiblingIndex(veilingLayerIndex);
        }

    }

}