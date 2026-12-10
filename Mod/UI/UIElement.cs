using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// A class standing in for the Overlay project's script of the same name on a UI object. The fields named as the script's get what its
/// Inspector holds (see UIBinder).
/// </summary>
public abstract class UIElement
{
    public UIBinder Binder { get; internal set; } // The UI the element belongs to.

    public Transform Transform { get; internal set; } // The object the script was on.
    public GameObject GameObject => Transform.gameObject;

    /// <summary>
    /// Called once, after the fields of every element are set.
    /// </summary>
    public virtual void Initialize() { }
}
