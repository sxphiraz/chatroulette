using UnityEngine;
using TMPro;

// Laat "endings found: X/Y" zien op het startscherm.
public class EndingsFoundText : MonoBehaviour
{
    public TMP_Text label;

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        label.text = "endings found: " + EndingTracker.FoundCount + "/" + EndingTracker.Total;
    }

    // rechtermuisknop op dit component in de Inspector > "Reset all endings"
    [ContextMenu("Reset all endings")]
    void ResetEndings()
    {
        EndingTracker.ResetAll();
        Refresh();
    }
}
