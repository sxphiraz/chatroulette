using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// BONUS: once u found every ending, u can go back and talk to the strangers u skipped.
// each conversation is a chain of DialogueNodes. the first node of each one sets the stranger's picture.
public class StrangerBonus : MonoBehaviour
{
    [Header("Other scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;
    public SkipHimEarly skipHimEarly;     // turned off in the bonus (no Next button from the main story)

    [Header("Start screen")]
    public GameObject startScreen;
    public Button bonusButton;            // "talk to the strangers", only shows when all endings are found
    public GameObject normalStartButton;  // the "Start a chat" button, replaced by the bonus button

    [Header("During the bonus")]
    public Button nextButton;             // go to the next stranger
    public DialogueNode[] conversations;  // the first node of each stranger, in order

    [Header("The end")]
    public GameObject endScreen;
    public TMP_Text endText;
    [TextArea] public string endWords = "he talked to all of them.\n\nbut this time, nobody stayed quiet.";
    public float typeSpeed = 0.06f;
    public string endingId = "not alone";

    int current = 0;
    bool running = false;

    void Start()
    {
        bool unlocked = EndingTracker.FoundCount >= EndingTracker.Total;
        bonusButton.gameObject.SetActive(unlocked);
        if (normalStartButton != null) normalStartButton.SetActive(!unlocked);

        bonusButton.onClick.AddListener(StartBonus);
        nextButton.onClick.AddListener(NextStranger);
        nextButton.gameObject.SetActive(false);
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

        // turn off main-story stuff that doesn't fit here
        if (skipHimEarly != null) skipHimEarly.enabled = false;
        chat.ignoreDelay = 99999f;   // the strangers don't nag u

        chat.OnConversationEnded += ConversationEnded;
        GameState.Reset();
        current = 0;
        StartCoroutine(Connect(current));
    }

    void OnDisable()
    {
        if (running) chat.OnConversationEnded -= ConversationEnded;
    }

    IEnumerator Connect(int index)
    {
        chat.chatLogText.text = ">searching...";
        if (chatAudio != null) chatAudio.PlayClick();
        yield return new WaitForSeconds(1.2f);

        chat.chatLogText.text = ">connected feel free to talk now";
        yield return new WaitForSeconds(0.8f);
        chat.BeginDialogue(conversations[index]);
    }

    void ConversationEnded()
    {
        if (current < conversations.Length - 1)
        {
            // more strangers to go
            nextButton.gameObject.SetActive(true);
        }
        else
        {
            // that was the last one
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

        // fade to black, type the last words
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

        // shows the ending box + play again
        EndingTracker.Record(endingId);
    }
}
