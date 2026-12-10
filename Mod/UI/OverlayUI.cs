using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// The overlay's UI (the Overlay project's IngameOverlay scene) over the game, shown while the mod is on.
/// </summary>
public class OverlayUI : ModFunction
{
    private const string PrefabPath = "Assets/ModExport/OverlayUI.prefab";
    private const string BindingsPath = "Assets/ModExport/OverlayUI.json";
    private const string IndicatorPrefabPath = "Assets/Resources/Prefabs/IngameOverlay/MinimapCanvas/StrategyPoint_VictoryPoint.prefab";

    private const int SortingOrder = 30000; // Over the game's UI (at most 32767).

    private static readonly Vector2 IndicatorOffset = new Vector2(-16.0f, -16.0f); // From the screen's top right corner.

    private GameObject root;
    private InputGate inputGate;
    private IngameAppController appController;

    /// <summary>
    /// Shows the UI, creating it the first time.
    /// </summary>
    public override void Activate()
    {
        if (root == null)
            CreateUI();

        root.SetActive(true);

        return;
    }

    /// <summary>
    /// Hides the UI, and gives the mouse buttons back to the game.
    /// </summary>
    public override void Deactivate()
    {
        inputGate?.SetClosed(false);
        if (root != null)
            root.SetActive(false);

        return;
    }

    /// <summary>
    /// Updates the apps. The mouse buttons are kept from the game while a canvas is there to be drawn on.
    /// </summary>
    public override void Update()
    {
        appController.Update();
        inputGate.SetClosed(appController.IsAnyActive<DrawableCanvas>());

        return;
    }

    /// <summary>
    /// Creates the UI, hidden. It survives the game's scene changes.
    /// </summary>
    private void CreateUI()
    {
        var prefab = ModAssets.Load<GameObject>(PrefabPath);
        var bindings = ModAssets.Load<TextAsset>(BindingsPath).text;

        var newRoot = Object.Instantiate(prefab); // Inactive, as exported.
        newRoot.name = "DoW4CastTool";
        Object.DontDestroyOnLoad(newRoot);
        newRoot.GetComponent<Canvas>().sortingOrder = SortingOrder;

        var binder = new UIBinder(newRoot.transform, bindings);
        appController = binder.Get<IngameAppController>();
        inputGate = new InputGate(newRoot.transform);
        appController.SetInputGate(inputGate);
        CreateIndicator(newRoot.transform);

        root = newRoot;

        return;
    }

    /// <summary>
    /// Creates the icon telling the mod is on: a green victory point at the top right corner.
    /// </summary>
    private static void CreateIndicator(Transform parent)
    {
        var indicator = Object.Instantiate(ModAssets.Load<GameObject>(IndicatorPrefabPath), parent, false);
        indicator.name = "ModIndicator";

        var image = indicator.GetComponent<Image>();
        image.color = Color.green;
        image.raycastTarget = false;

        var rectTransform = image.rectTransform;
        rectTransform.anchorMin = Vector2.one;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.pivot = Vector2.one;
        rectTransform.anchoredPosition = IndicatorOffset;

        return;
    }
}
