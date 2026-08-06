using UnityEngine.UI;
using static GlobalInputSystem;
using DeviceType = GlobalInputSystem.DeviceType;
using KeyCode = SharpHook.Data.KeyCode;
using Debug = UnityEngine.Debug;

public class MinimapCanvas : DrawableCanvas
{
    public RawImage RawImg_MinimapCanvas_Background;

    protected override void Awake()
    {
        base.Awake();

        var selectedMapData = MatchDataManager.Instance.GetCurrentMap();
        if (selectedMapData == null)
        {
            Debug.LogWarning($"[{nameof(MinimapCanvas)}] No selected map acquired. Return to the Outgame.");

            SceneChanger.SceneChange(SceneName.OutgameOverlay);
            return;
        }

        var texture_minimap = selectedMapData.MinimapTexture;
        RawImg_MinimapCanvas_Background.texture = texture_minimap;

        return;
    }

    public override void InitializeInputs()
    {
        base.InitializeInputs();

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcTab,
            InputState.Pressed,
            (self) => IngameAppController.Instance.SetAppActive<ScreenCanvas>(true)
        );

        return;
    }

}
