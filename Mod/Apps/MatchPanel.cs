using System.Collections.Generic;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The panel of the match's teams and players.
/// </summary>
public class MatchPanel : UtilityAppBase
{
    public GameObject standingByTemplate;
    public List<GameObject> templates;

    /// <summary>
    /// Shows the standing-by display: no match yet.
    /// </summary>
    public override void Initialize()
    {
        templates.ForEach(template => template.SetActive(false));
        standingByTemplate.SetActive(true);

        return;
    }
}
