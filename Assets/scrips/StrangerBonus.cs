using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StrangerBonus : MonoBehaviour
{
    [Header("Andere scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;
    public SkipHimEarly skipHimEarly;

    [Header("Startscherm")]
    public GameObject startScreen;
    public Button bonusButton;
    public GameObject normalStartButton;

    [Header("Tijdens de bonus")]
    public Button nextButton;
    public DialogueNode[] conversations;

    [Header("Het einde")]
    public GameObject endScreen;
    public TMP_Text endText;
    [TextArea] public string endWords = "he talked to all of them.\n\nbut this time, nobody stayed quiet.";
    public float typeSpeed = 0.06f;
    public string endingId = EndingTracker.BonusId;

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

        if (skipHimEarly != null) skipHimEarly.enabled = false;
        chat.ignoreDelay = 99999f;

        chat.OnConversationEnded += ConversationEnded;
        GameState.Reset();
        current = 0;
        StartCoroutine(Connect(current));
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
            nextButton.gameObject.SetActive(true);
        }
        else
        {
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

        EndingTracker.Record(endingId);
    }
}
