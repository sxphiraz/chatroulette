using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class MapEnding
{
    public string id;
    public string howToGetIt;
    public Image box;
    public TMP_Text nameText;
    public TMP_Text howText;
}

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

        bool allFound = EndingTracker.FoundCount >= EndingTracker.Total;
        bool bonusFound = EndingTracker.Has(bonus.id);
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
