using System.Collections.Generic;

namespace DoW4CastTool.Mod;

/// <summary>
/// A UI object with a tooltip.
/// </summary>
public class TooltipTarget : UIElement
{
    public static readonly List<TooltipTarget> All = new List<TooltipTarget>();

    public string Content;

    /// <summary>
    /// Registers the target.
    /// </summary>
    public override void Initialize() => All.Add(this);
}
