using System;
using UnityEngine;
using UnityEngine.UI;

public abstract class Helper : MonoBehaviour
{
    public Toggle foldingToggle;
    public GameObject foldableArea;

    // Shared by every helper: folding one folds them all (see ShareFolding).
    private static bool unfolded = true; // AppHelper's folding toggle starts on.
    private static event Action<bool> FoldingChanged;

    /// <summary>
    /// Follows the shared folding: from now, and whenever any helper's toggle changes it.
    /// </summary>
    protected virtual void Awake()
    {
        foldingToggle.onValueChanged.AddListener(ShareFolding);
        FoldingChanged += SetFolding;
        SetFolding(unfolded);

        return;
    }

    /// <summary>
    /// Stops following the shared folding.
    /// </summary>
    protected virtual void OnDestroy()
    {
        FoldingChanged -= SetFolding;

        return;
    }

    /// <summary>
    /// Makes this toggle's folding the shared one, applied to every helper.
    /// </summary>
    private void ShareFolding(bool unfolded)
    {
        Helper.unfolded = unfolded;
        FoldingChanged?.Invoke(unfolded);

        return;
    }

    /// <summary>
    /// Folds or unfolds this helper, its toggle following without notifying (see ShareFolding).
    /// </summary>
    public void SetFolding(bool unfolded)
    {
        foldingToggle.SetIsOnWithoutNotify(unfolded);
        foldableArea.SetActive(unfolded);

        return;
    }

} // end of class