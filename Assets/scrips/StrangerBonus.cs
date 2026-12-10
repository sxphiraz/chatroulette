using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// BONUS: heb je alle eindes gevonden, dan kun je terug en praten met de vreemden die je hebt geskipt.
// Elk gesprek is een rijtje DialogueNodes. De eerste node van elk gesprek zet de foto van die vreemde.
// Je komt erachter dat hij met allemaal heeft gepraat, en samen rapporteren jullie hem.
public class StrangerBonus : MonoBehaviour
{
    [Header("Andere scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;
    public SkipHimEarly skipHimEarly;       // staat uit tijdens de bonus (geen Next-knop van het hoofdverhaal)

    [Header("Startscherm")]
    public GameObject startScreen;
    public Button bonusButton;              // "talk to the strangers", alleen zichtbaar als alle eindes gevonden zijn
    public GameObject normalStartButton;    // de "Start a chat"-knop, wordt vervangen door de bonusknop

    [Header("Tijdens de bonus")]
    public Button nextButton;               // naar de volgende vreemde
    public DialogueNode[] conversations;    // de eerste node van elke vreemde, op volgorde

    [Header("Het einde")]
    public GameObject endScreen;
    public TMP_Text endText;
    [TextArea] public string endWords = "he talked to all of them.\n\nbut this time, nobody stayed quiet.";
    public float typeSpeed = 0.06f;
    public string endingId = EndingTracker.BonusId;

    int current = 0;        // bij welke vreemde we nu zijn
    bool running = false;

    void Start()
    {
        // de bonusknop alleen laten zien als alle eindes gevonden zijn
        bool unlocked = EndingTracker.FoundCount >= EndingTracker.Total;
        bonusButton.gameObject.SetActive(unlocked);
        if (normalStartButton != null) normalStartButton.SetActive(!unlocked);

        bonusButton.onClick.AddListener(StartBonus);
        nextButton.onClick.AddListener(NextStranger);
        nextButton.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (running) chat.OnConversationEnded -= ConversationEnded;
    }

    void StartBonus()
    {
        running = true;
        startScreen.SetActive(false);
        if (chatAudio != null)
        {
            chatAudio.PlayClick();
            chatAudio.StartAmbience();
        }

        // dingen van het hoofdverhaal uitzetten die hier niet passen
        if (skipHimEarly != null) skipHimEarly.enabled = false;
        chat.ignoreDelay = 99999f;      // de vreemden gaan niet zeuren als je niks doet

        chat.OnConversationEnded += ConversationEnded;
        GameState.Reset();
        current = 0;
        StartCoroutine(Connect(current));
    }

    // verbinden met de volgende vreemde
    IEnumerator Connect(int index)
    {
        chat.chatLogText.text = ">searching...";
        if (chatAudio != null) chatAudio.PlayClick();
        yield return new WaitForSeconds(1.2f);

        chat.chatLogText.text = ">connected feel free to talk now";
        yield return new WaitForSeconds(0.8f);
        chat.BeginDialogue(conversations[index]);
    }

    // een gesprek is afgelopen
    void ConversationEnded()
    {
        if (current < conversations.Length - 1)
        {
            // er zijn nog meer vreemden
            nextButton.gameObject.SetActive(true);
        }
        else
        {
            // dat was de laatste
            StartCoroutine(Finish());
        }
    }

    void NextStranger()
    {
        nextButton.gameObject.SetActive(false);
        current++;
        StartCoroutine(Connect(current));
    }

    IEnumerator Finish()
    {
        yield return new WaitForSeconds(2.5f);

        // zwart scherm, de laatste woorden typen zich
        endText.text = endWords;
        endText.maxVisibleCharacters = 0;
        endScreen.SetActive(true);
        yield return new WaitForSeconds(1.5f);

        endText.ForceMeshUpdate();
        int total = endText.textInfo.characterCount;
        for (int i = 1; i <= total; i++)
        {
            endText.maxVisibleCharacters = i;
            bool newLine = endText.textInfo.characterInfo[i - 1].character == '\n';
            yield return new WaitForSeconds(newLine ? 0.7f : typeSpeed);
        }

        // laat het eindes-vakje en "play again" zien
        EndingTracker.Record(endingId);
    }
}
