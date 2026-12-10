using UnityEngine.InputSystem;

namespace DoW4CastTool.Mod;

/// <summary>
/// The canvas over the entire screen.
/// </summary>
public class ScreenCanvas : DrawableCanvas
{
    /// <summary>
    /// Starts blank each time it is shown.
    /// </summary>
    public override void OnActivated()
    {
        base.OnActivated();
        Clear();

        return;
    }

    /// <summary>
    /// The middle button clears the canvas.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (Mouse.current.middleButton.wasPressedThisFrame)
            Clear();

        return;
    }
}
