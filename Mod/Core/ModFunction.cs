namespace DoW4CastTool.Mod;

/// <summary>
/// A function of the mod, switched on and off with it (see ModCore).
/// </summary>
public abstract class ModFunction
{
    /// <summary>
    /// Called each time the mod is turned on.
    /// </summary>
    public abstract void Activate();

    /// <summary>
    /// Called each time the mod is turned off. Must also undo an Activate that failed halfway.
    /// </summary>
    public abstract void Deactivate();

    /// <summary>
    /// Called each frame while the mod is on.
    /// </summary>
    public abstract void Update();
}
