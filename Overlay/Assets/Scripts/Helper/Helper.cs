using UnityEngine;
using UnityEngine.UI;

public abstract class Helper : MonoBehaviour
{
    public Toggle foldingToggle;
    public GameObject foldableArea;

    protected virtual void Awake()
    {
        foldingToggle.onValueChanged.AddListener(SetFolding);
        SetFolding(foldingToggle.isOn);

        return;
    }

    public void SetFolding(bool unfolded)
    {
        foldableArea.SetActive(unfolded);

        return;
    }

} // end of class