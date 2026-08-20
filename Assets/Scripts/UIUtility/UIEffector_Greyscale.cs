using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIEffector_Greyscale : MonoBehaviour
{
    [SerializeField] private float dimming = 0.4f;

    private Graphic[] graphics;
    private Color[] originalColors;
    private Material[] originalMaterials;
    private bool[] isTMProGraphic;

    private static Material greyscaleMaterial;

    void Awake()
    {
        if (greyscaleMaterial == null)
        {
            var shader = Shader.Find("CFLTool/shd_uiGreyscale");
            greyscaleMaterial = new Material(shader);
        }

        return;
    }

    private void OnEnable()
        => Enable();

    private void OnDisable()
        => Disable();

    private void Enable()
    {
        CacheOriginalValue();

        for (var i = 0; i < graphics.Length; i++)
        {
            if (isTMProGraphic[i])
            {
                var orig = originalColors[i];
                var lum = 0.299f * orig.r + 0.587f * orig.g + 0.114f * orig.b;

                graphics[i].color = new Color(lum * dimming, lum * dimming, lum * dimming, orig.a);
            }
            else
            {
                graphics[i].material = greyscaleMaterial;
            }
        }

        return;
    }

    private void Disable()
    {
        for (var i = 0; i < graphics.Length; i++)
        {
            if (isTMProGraphic[i])
                graphics[i].color = originalColors[i];
            else
                graphics[i].material = originalMaterials[i];
        }

        return;
    }

    private void CacheOriginalValue()
    {
        graphics = GetComponentsInChildren<Graphic>(true);
        originalColors = new Color[graphics.Length];
        originalMaterials = new Material[graphics.Length];
        isTMProGraphic = new bool[graphics.Length];

        for (var i = 0; i < graphics.Length; i++)
        {
            if (graphics[i].TryGetComponent<UIEffector_Greyscale>(out var uifx_greyScale) && uifx_greyScale.enabled)
                continue;

            originalColors[i] = graphics[i].color;
            originalMaterials[i] = graphics[i].material;
            isTMProGraphic[i] = graphics[i] is TextMeshProUGUI;
        }

        return;
    }

}