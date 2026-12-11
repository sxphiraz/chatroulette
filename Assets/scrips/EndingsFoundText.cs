using UnityEngine;
using TMPro;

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

    [ContextMenu("Reset all endings")]
    void ResetEndings()
    {
        EndingTracker.ResetAll();
        Refresh();
    }
}
