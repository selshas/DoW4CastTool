using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.UIElements;
using UnityEngine.InputSystem.HID;
using System.Linq;

public class UIEffector_Greyscale : MonoBehaviour
{
    [SerializeField] [Range(0.0f, 1.0f)] private float dimming = 0.4f;

    private UIEffector_Greyscale parentEffector = null;

    private List<UIEffector_Greyscale> childEffectors = new List<UIEffector_Greyscale>();

    private Dictionary<Graphic, GraphicsStateCache> graphicCache = new Dictionary<Graphic, GraphicsStateCache>();

    private bool isDimmed = false;

    private class GraphicsStateCache
    {
        public Color Color;
        public Material Material;
        public bool IsTMProGraphic;
    }

    private static Shader greyscaleShader;
    private Material greyscaleMaterial;
    private int dimmingPropertyId = Shader.PropertyToID("_Dimming");

    private bool applicationQuitting;

    void Awake()
    {
        if (greyscaleShader == null)
        {
            greyscaleShader = Shader.Find("UIEffect/shd_uiGreyscale");
        }

        if (greyscaleMaterial == null)
        {
            greyscaleMaterial = new Material(greyscaleShader);
            greyscaleMaterial.name = "UIEffect_Greyscale";
        }

        isDimmed = enabled;

        return;
    }

    private void OnEnable()
    {
        Undim(); // Restore initial state first
        Dim();

        return;
    }

    private void OnDisable()
    {
        if (applicationQuitting)
            return;

        Undim();

        if (parentEffector != null)
            Dim();

        return;
    }

    private void OnApplicationQuit()
        => applicationQuitting = true;


    private void CollectGraphics()
    {
        childEffectors.Clear();
        graphicCache.Clear();

        var bfs = new Queue<Transform>();
        bfs.Enqueue(transform);

        while (bfs.TryDequeue(out var current))
        {
            // Enqueue children
            for (var i = 0; i < current.childCount; i++)
            {
                var child = current.GetChild(i);

                // UIEffector_Greyscale has its own boundry for its subtree.
                if (child.TryGetComponent<UIEffector_Greyscale>(out var childEffector))
                {
                    childEffector.parentEffector = this;
                    childEffectors.Add(childEffector);

                    continue;
                }
                bfs.Enqueue(child);
            }

            if (!current.TryGetComponent<Graphic>(out var graphic))
                continue;

            graphicCache.TryAdd(graphic, null);
        }

        return;
    }

    private void CacheOriginalValue()
    {
        CollectGraphics();

        var graphics = graphicCache.Keys.ToArray();
        for (var i = 0; i < graphics.Length; i++)
        {
            var graphic = graphics[i];
            var cachedValue = graphicCache[graphic];

            if (cachedValue == null)
            {
                cachedValue = new GraphicsStateCache();
                graphicCache[graphic] = cachedValue;
            }

            cachedValue.Color = graphic.color;
            cachedValue.Material = graphic.material;
            cachedValue.IsTMProGraphic = graphic is TextMeshProUGUI;
        }

        return;
    }

    private float GetInheritedDimming()
    {
        var result = enabled ? dimming : 1.0f;

        if (parentEffector != null)
        {
            var queue = new Queue<UIEffector_Greyscale>();
            queue.Enqueue(parentEffector);

            while (queue.TryDequeue(out var effector))
            {
                if (effector.parentEffector != null)
                    queue.Enqueue(effector.parentEffector);

                if (effector.enabled)
                    result *= effector.dimming;
            }
        }

        return Mathf.Clamp01(result);
    }

    private void Dim()
    {
        var dimming = GetInheritedDimming();
        if (dimming == 1.0f)
            return;

        isDimmed = true;

        CacheOriginalValue();

        foreach (var cache in graphicCache)
        {
            var graphic = cache.Key;
            var value = cache.Value;

            if (value.IsTMProGraphic)
            {
                var orig = graphic.color;
                var lum = 0.299f * orig.r + 0.587f * orig.g + 0.114f * orig.b;

                graphic.color = new Color(lum * dimming, lum * dimming, lum * dimming, orig.a);
            }
            else
            {
                greyscaleMaterial.SetFloat(dimmingPropertyId, dimming);
                graphic.material = greyscaleMaterial;
            }
        }


        foreach (var childEffector in childEffectors)
        {
            childEffector.Undim();
            childEffector.Dim();
        }

        return;
    }

    private void Undim()
    {
        isDimmed = false;

        foreach (var cache in graphicCache)
        {
            var graphic = cache.Key;
            var cachedValue = cache.Value;
            if (cachedValue == null)
                continue;

            if (cachedValue.IsTMProGraphic)
                graphic.color = cachedValue.Color;
            else
                graphic.material = cachedValue.Material;
        }


        foreach (var childEffector in childEffectors)
        {
            childEffector.Undim();
            
            if (childEffector.enabled)
                childEffector.Dim();
        }

        return;
    }

}