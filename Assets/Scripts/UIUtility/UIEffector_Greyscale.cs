using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class UIEffector_Greyscale : MonoBehaviour
{
    [SerializeField] [Range(0.0f, 1.0f)] private float dimming = 0.4f;

    private UIEffector_Greyscale parentEffector = null;

    private List<UIEffector_Greyscale> childEffectors = new List<UIEffector_Greyscale>();

    private Dictionary<Graphic, GraphicsStateCache> graphicsCache = new Dictionary<Graphic, GraphicsStateCache>();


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
        graphicsCache.Clear();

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
                    childEffector.CollectGraphics();
                    childEffector.parentEffector = this;

                    childEffectors.Add(childEffector);

                    continue;
                }

                bfs.Enqueue(child);
            }

            if (!current.TryGetComponent<Graphic>(out var graphic))
                continue;

            graphicsCache.Add(graphic, new GraphicsStateCache());
        }

        return;
    }

    private void CacheOriginalValue(bool collectingGraphics = true)
    {
        if (collectingGraphics)
            CollectGraphics();

        foreach (var cache in graphicsCache)
        {
            var graphics = cache.Key;
            cache.Value.Color = graphics.color;
            cache.Value.Material = graphics.material;
            cache.Value.IsTMProGraphic = graphics is TextMeshProUGUI;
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

        CacheOriginalValue();

        foreach (var cache in graphicsCache)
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
        foreach (var cache in graphicsCache)
        {
            var graphic = cache.Key;
            var value = cache.Value;

            if (value.IsTMProGraphic)
                graphic.color = value.Color;
            else
                graphic.material = value.Material;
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