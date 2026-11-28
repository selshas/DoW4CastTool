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

        var selectedMapData = MatchDataManager.Instance.GetMapData();
        if (selectedMapData == null)
        {
            Debug.LogError($"[{nameof(MinimapCanvas)}] Map '{MatchDataManager.Instance.MatchData.MapName}' is not in the content. Showing the placeholder minimap.");
            RawImg_MinimapCanvas_Background.texture = MapDataLoader.NotFoundTexture;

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

} // end of class