namespace DoW4CastTool.Mod;

/// <summary>
/// An app of the overlay, shown and hidden by IngameAppController.
/// </summary>
public abstract class UtilityAppBase : UIElement
{
    public int ExclusionGroup = -1; // Showing an app hides the others of its group; -1: no group.

    public bool IsActive => GameObject.activeSelf;

    /// <summary>
    /// Called when the app is shown.
    /// </summary>
    public virtual void OnActivated() { }

    /// <summary>
    /// Called each frame while the app is shown.
    /// </summary>
    public virtual void Update() { }
}
