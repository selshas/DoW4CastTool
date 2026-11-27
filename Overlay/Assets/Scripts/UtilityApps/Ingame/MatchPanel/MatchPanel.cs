using System.Collections.Generic;
using UnityEngine;

public class MatchPanel : UtilityAppBase
{
    public List<MatchPanelTemplate> templates;

    /// <summary>
    /// No hotkey bindings for MatchPanel.
    /// </summary>
    public override void InitializeInputs() { }

    private void Awake()
    {
        var matchMode = MatchDataManager.Instance.CurrentMatchMode;

        // Override matchMode when TeamCount is 2.
        if ((matchMode == MatchMode.FreeForAll || matchMode == MatchMode.Free) && MatchDataManager.Instance.MatchData.Teams.Count == 2)
            matchMode = MatchMode.NvM;

        Debug.Log($"[{nameof(MatchPanel)}] Select Template by match mode '{matchMode}'");

        var template = templates.Find(x => x.MatchMode == matchMode);
        if (template == null)
            template = templates.Find(x => (x.MatchMode & matchMode) == matchMode);

        templates.ForEach(x => x.gameObject.SetActive(x == template));

        template.SetData(MatchDataManager.Instance.MatchData);

        return;
    }

}