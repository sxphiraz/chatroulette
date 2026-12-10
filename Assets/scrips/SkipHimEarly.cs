using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// "skip him early" ending: a Next button that works until he gets weird.
// if u skip him in time, a few strangers flash by... then the next feed is ur own webcam.
public class SkipHimEarly : MonoBehaviour
{
    [Header("Other scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;

    [Header("Next button")]
    public Button nextButton;
    public DialogueNode lockNode;          // when this node starts, it's too late to skip

    [Header("Feeds")]
    public Image partnerFeed;
    public Sprite[] strangerSprites;       // the random strangers that flash by
    public Texture2D yourCamTexture;       // the background image (ur webcam is baked into it)
    public Rect yourCamRect = new Rect(35, 162, 465, 347); // where ur webcam is in that image (pixels, from bottom left)

    [Header("Words")]
    public string[] newStrangerLines = { "hiii", "asl?" };
    public string[] hisLines = { "found u", "u cant skip me" };
    [TextArea] public string endingWords = "u skipped him.\n\nhe didnt skip u.";

    [Header("Ending screen")]
    public GameObject endingScreen;
    public TMP_Text endingText;
    public AudioSource endSting;           // knock at the very end
    public float endingTypeSpeed = 0.06f;

    bool locked = false;
    bool skipped = false;

    void Awake()
    {
        nextButton.onClick.AddListener(Skip);
        nextButton.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        chat.OnNodeStarted += NodeStarted;
    }

    void OnDisable()
    {
        chat.OnNodeStarted -= NodeStarted;
    }

    void NodeStarted(DialogueNode node)
    {
        if (skipped) return;

        if (node == lockNode)
        {
            // he just got weird, too late now
            locked = true;
            nextButton.interactable = false;
        }
        else if (!locked)
        {
            nextButton.gameObject.SetActive(true);
            nextButton.interactable = true;
        }
    }

    void Skip()
    {
        if (locked || skipped) return;
        skipped = true;
        nextButton.gameObject.SetActive(false);
        chat.StopChat();
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        if (chatAudio != null) chatAudio.PlayClick();

        // 1. he's gone, looking for someone new
        chat.chatLogText.text = ">stranger has disconnected\n>searching...";
        partnerFeed.color = Color.white;

        // 2. a few strangers flash by
        for (int i = 0; i < 4; i++)
        {
            partnerFeed.sprite = strangerSprites[Random.Range(0, strangerSprites.Length)];
            if (chatAudio != null) chatAudio.PlayClick();
            yield return new WaitForSeconds(Random.Range(0.35f, 0.6f));
        }

        // 3. a normal stranger. phew
        chat.chatLogText.text = ">connected feel free to talk now";
        yield return new WaitForSeconds(1.2f);
        foreach (string line in newStrangerLines)
            yield return PartnerSays(line);

        yield return new WaitForSeconds(1f);

        // 4. the feed glitches...
        for (int i = 0; i < 8; i++)
        {
            partnerFeed.color = (i % 2 == 0) ? Color.black : Color.white;
            yield return new WaitForSeconds(0.06f);
        }

        // ...and now it's ur own room
        partnerFeed.color = Color.white;
        partnerFeed.sprite = Sprite.Create(yourCamTexture, yourCamRect, new Vector2(0.5f, 0.5f));
        yield return new WaitForSeconds(1.5f);

        foreach (string line in hisLines)
            yield return PartnerSays(line);

        yield return new WaitForSeconds(2f);

        // 5. hard cut to black
        endingText.text = "";
        endingText.maxVisibleCharacters = 0;
        endingScreen.SetActive(true);
        yield return new WaitForSeconds(2f);

        endingText.text = GameState.Fill(endingWords);
        yield return TypeEnding(endingText);
        EndingTracker.Record("skipEarly");

        yield return new WaitForSeconds(2.5f);
        if (endSting != null && endSting.clip != null)
            endSting.Play();
    }

    // shows "stranger is typing", then the message
    IEnumerator PartnerSays(string line)
    {
        chat.typingIndicatorCover.SetActive(false);
        yield return new WaitForSeconds(Random.Range(1.0f, 1.6f));
        chat.typingIndicatorCover.SetActive(true);
        chat.AppendToChatLog("Partner", line);
        yield return new WaitForSeconds(0.6f);
    }

    IEnumerator TypeEnding(TMP_Text text)
    {
        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        for (int i = 1; i <= total; i++)
        {
            text.maxVisibleCharacters = i;
            bool newLine = text.textInfo.characterInfo[i - 1].character == '\n';
            yield return new WaitForSeconds(newLine ? 0.7f : endingTypeSpeed);
        }
    }
}
