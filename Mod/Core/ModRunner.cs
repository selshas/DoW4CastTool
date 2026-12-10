using System;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's only MonoBehaviour: passes Unity's frame updates and IMGUI events to the core, which is plain C#.
/// (IL2CPP injection takes no generic base class and no serialized field, so nothing else of the mod is a MonoBehaviour.)
/// </summary>
public class ModRunner : MonoBehaviour
{
    internal static ModCore Core; // Static: the injected type takes no managed field.

    public ModRunner(IntPtr pointer) : base(pointer) { }

    /// <summary>
    /// Updates the core each frame.
    /// </summary>
    private void Update() => Core.Update();

    /// <summary>
    /// Draws the core's IMGUI.
    /// </summary>
    private void OnGUI() => Core.DrawGUI();
}
