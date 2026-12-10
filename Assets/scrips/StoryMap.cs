using UnityEngine;
using UnityEngine.UI;
using TMPro;

// one ending box on the story map
[System.Serializable]
public class MapEnding
{
    public string id;               // same id as in EndingTracker
    public string howToGetIt;       // shown once u found it, like "report him (2+ proof)"
    public Image box;
    public TMP_Text nameText;
    public TMP_Text howText;
}

// the flowchart of the whole story. found endings show their name, the rest show ???
public class StoryMap : MonoBehaviour
{
    public GameObject panel;
    public Button openButton;
    public Button closeButton;
    public TMP_Text progressText;

    public MapEnding[] endings;
    public MapEnding bonus;

    Color foundColor = new Color(0.16f, 0.42f, 0.28f);
    Color lockedColor = new Color(0.22f, 0.22f, 0.25f);

    void Start()
    {
        panel.SetActive(false);
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
    }

    void Open()
    {
        Refresh();
        panel.SetActive(true);
    }

    void Close()
    {
        panel.SetActive(false);
    }

    void Refresh()
    {
        foreach (MapEnding e in endings)
            Fill(e, EndingTracker.Has(e.id));

        // the bonus: locked until every ending is found
        bool allFound = EndingTracker.FoundCount >= EndingTracker.Total;
        bool bonusFound = PlayerPrefs.GetInt("ending_" + bonus.id, 0) == 1;
        Fill(bonus, bonusFound);
        if (!bonusFound)
            bonus.howText.text = allFound ? "unlocked! start screen" : "find every ending first";

        progressText.text = "endings found: " + EndingTracker.FoundCount + "/" + EndingTracker.Total;
    }

    void Fill(MapEnding e, bool found)
    {
        e.nameText.text = found ? EndingTracker.NameOf(e.id) : "???";
        e.howText.text = found ? e.howToGetIt : "???";
        e.box.color = found ? foundColor : lockedColor;
    }
}
