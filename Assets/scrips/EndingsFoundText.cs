using UnityEngine;
using TMPro;

// shows "endings found: X/Y" (put it on a text on the start screen)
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

    // right click this component in the inspector -> "Reset all endings"
    [ContextMenu("Reset all endings")]
    void ResetEndings()
    {
        EndingTracker.ResetAll();
        Refresh();
    }
}
