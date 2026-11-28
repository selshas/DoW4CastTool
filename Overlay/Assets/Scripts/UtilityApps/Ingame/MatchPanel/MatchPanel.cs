using System.Collections.Generic;
using UnityEngine;

public class MatchPanel : UtilityAppBase
{
    public GameObject standingByTemplate;
    public List<MatchPanelTemplate> templates;

    /// <summary>
    /// No hotkey bindings for MatchPanel.
    /// </summary>
    public override void InitializeInputs() { }

    /// <summary>
    /// Shows the current match, and follows its changes while the panel is active.
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();

        MatchDataManager.MatchDataChanged += ShowMatch;
        ShowMatch();

        return;
    }

    /// <summary>
    /// Stops following the match while the panel is inactive.
    /// </summary>
    private void OnDisable()
    {
        MatchDataManager.MatchDataChanged -= ShowMatch;

        return;
    }

    /// <summary>
    /// Shows the template of the match's mode, filled with the match. No match: no template (the no data state).
    /// </summary>
    private void ShowMatch()
    {
        if (!MatchDataManager.Instance.HasMatch)
        {
            templates.ForEach(x => x.gameObject.SetActive(false));
            standingByTemplate.SetActive(true);
            return;
        }

        var matchMode = MatchDataManager.Instance.CurrentMatchMode;

        // Override matchMode when TeamCount is 2.
        if ((matchMode == MatchMode.FreeForAll || matchMode == MatchMode.Free) && MatchDataManager.Instance.MatchData.Teams.Count == 2)
            matchMode = MatchMode.NvM;

        Debug.Log($"[{nameof(MatchPanel)}] Select Template by match mode '{matchMode}'");

        var template = templates.Find(x => x.MatchMode == matchMode);
        if (template == null)
            template = templates.Find(x => (x.MatchMode & matchMode) == matchMode);

        template.SetData(MatchDataManager.Instance.MatchData);

        templates.ForEach(x => x.gameObject.SetActive(x == template));
        standingByTemplate.SetActive(false);

        return;
    }

} // end of class