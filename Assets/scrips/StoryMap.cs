using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Eén vakje met een einde op de verhaalkaart
[System.Serializable]
public class MapEnding
{
    public string id;               // hetzelfde id als in EndingTracker
    public string howToGetIt;       // zichtbaar zodra je het hebt gevonden, bv. "report him w 2+ proof"
    public Image box;
    public TMP_Text nameText;
    public TMP_Text howText;
}

// De verhaalkaart (story map): een schema van het hele verhaal.
// Gevonden eindes laten hun naam zien, de rest staat op ???
public class StoryMap : MonoBehaviour
{
    public GameObject panel;
    public Button openButton;
    public Button closeButton;
    public TMP_Text progressText;

    public MapEnding[] endings;
    public MapEnding bonus;

    Color foundColor = new Color(0.16f, 0.42f, 0.28f);     // groen
    Color lockedColor = new Color(0.22f, 0.22f, 0.25f);    // grijs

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

    // alle vakjes bijwerken
    void Refresh()
    {
        foreach (MapEnding e in endings)
            Fill(e, EndingTracker.Has(e.id));

        // de bonus: op slot totdat je alle eindes hebt
        bool allFound = EndingTracker.FoundCount >= EndingTracker.Total;
        bool bonusFound = EndingTracker.Has(bonus.id);
        Fill(bonus, bonusFound);
        if (!bonusFound)
            bonus.howText.text = allFound ? "unlocked! start screen" : "find every ending first";

        progressText.text = "endings found: " + EndingTracker.FoundCount + "/" + EndingTracker.Total;
    }

    // één vakje: gevonden = groen met naam, anders grijs met ???
    void Fill(MapEnding e, bool found)
    {
        e.nameText.text = found ? EndingTracker.NameOf(e.id) : "???";
        e.howText.text = found ? e.howToGetIt : "???";
        e.box.color = found ? foundColor : lockedColor;
    }
}
