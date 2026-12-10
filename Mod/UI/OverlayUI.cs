using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The overlay's UI (the Overlay project's IngameOverlay scene) over the game, shown while the mod is on.
/// </summary>
public class OverlayUI : ModFunction
{
    private const int SortingOrder = 30000; // Over the game's UI (at most 32767).

    private GameObject root;
    private InputGate inputGate;
    private IngameAppController appController;
    private TooltipManager tooltipManager;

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
    /// Hides the UI, and gives the input back to the game.
    /// </summary>
    public override void Deactivate()
    {
        inputGate?.Update(false);
        if (root != null)
            root.SetActive(false);

        return;
    }

    /// <summary>
    /// Updates the match and the apps. The input the canvases use is kept from the game while one is there to be drawn on: in a battle.
    /// </summary>
    public override void Update()
    {
        MatchDataManager.Update();

        appController.Update();
        inputGate.Update(MatchDataManager.IsBattleRunning && appController.IsAnyActive<DrawableCanvas>());

        tooltipManager.Update();

        return;
    }

    /// <summary>
    /// Creates the UI, hidden. It survives the game's scene changes.
    /// </summary>
    private void CreateUI()
    {
        var binder = UIBinder.Create("OverlayUI");
        var newRoot = binder.Root.gameObject;
        newRoot.name = "DoW4CastTool";
        Object.DontDestroyOnLoad(newRoot);
        newRoot.GetComponent<Canvas>().sortingOrder = SortingOrder;

        inputGate = new InputGate(newRoot.transform);
        appController = binder.Get<IngameAppController>();
        appController.SetInputGate(inputGate);
        tooltipManager = binder.Get<TooltipManager>();

        root = newRoot;

        return;
    }
}
