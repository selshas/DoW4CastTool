using SharpHook.Data;
using static GlobalInputSystem;

public class ScreenCanvas : DrawableCanvas
{
    protected override void OnEnable()
    {
        Clear();

        base.OnEnable();

        return;
    }

    private void OnDisable()
    {
    }

    public override void InitializeInputs()
    {
        base.InitializeInputs();

        AddInputCmd(
            DeviceType.Mouse, (uint)MouseButton.Button3,
            InputState.Pressed,
            (self) => Clear()
        );

        AddInputCmd(
            DeviceType.Keyboard, (uint)KeyCode.VcTab,
            InputState.Pressed, 
            (self) => IngameAppController.Instance.SetAppActive<MinimapCanvas>(true)
        );

        return;
    }

}