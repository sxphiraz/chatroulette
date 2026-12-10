using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Einde "u cant skip me": een Next-knop die werkt totdat hij raar begint te doen.
// Skip je hem op tijd, dan komen er een paar vreemden voorbij... en daarna is het volgende beeld je eigen webcam.
public class SkipHimEarly : MonoBehaviour
{
    [Header("Andere scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;

    [Header("Next-knop")]
    public Button nextButton;
    public DialogueNode lockNode;           // als deze node begint, is het te laat om te skippen

    [Header("Webcambeelden")]
    public Image partnerFeed;
    public Sprite[] strangerSprites;        // de willekeurige vreemden die voorbijflitsen
    public Texture2D yourCamTexture;        // de achtergrondafbeelding (haar webcam zit erin)
    public Rect yourCamRect = new Rect(35, 162, 465, 347);  // waar haar webcam in die afbeelding zit (pixels, vanaf linksonder)

    [Header("Teksten")]
    public string[] newStrangerLines = { "hiii", "asl?" };
    public string[] hisLines = { "found u", "u cant skip me" };
    [TextArea] public string endingWords = "u skipped him.\n\nhe didnt skip u.";

    [Header("Eindscherm")]
    public GameObject endingScreen;
    public TMP_Text endingText;
    public AudioSource endSting;            // geklop helemaal aan het eind
    public float endingTypeSpeed = 0.06f;

    bool locked = false;    // te laat om te skippen
    bool skipped = false;   // al geskipt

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

    // bij elke nieuwe node checken of de knop nog mag werken
    void NodeStarted(DialogueNode node)
    {
        if (skipped) return;

        if (node == lockNode)
        {
            // hij wordt net raar, nu is het te laat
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

        // 1. hij is weg, op zoek naar iemand nieuws
        chat.chatLogText.text = ">stranger has disconnected\n>searching...";
        partnerFeed.color = Color.white;

        // 2. een paar vreemden flitsen voorbij
        for (int i = 0; i < 4; i++)
        {
            partnerFeed.sprite = strangerSprites[Random.Range(0, strangerSprites.Length)];
            if (chatAudio != null) chatAudio.PlayClick();
            yield return new WaitForSeconds(Random.Range(0.35f, 0.6f));
        }

        // 3. een normaal iemand. pfoe
        chat.chatLogText.text = ">connected feel free to talk now";
        yield return new WaitForSeconds(1.2f);
        foreach (string line in newStrangerLines)
            yield return PartnerSays(line);

        yield return new WaitForSeconds(1f);

        // 4. het beeld hapert...
        for (int i = 0; i < 8; i++)
        {
            partnerFeed.color = (i % 2 == 0) ? Color.black : Color.white;
            yield return new WaitForSeconds(0.06f);
        }

        // ...en nu is het haar eigen kamer
        partnerFeed.color = Color.white;
        partnerFeed.sprite = Sprite.Create(yourCamTexture, yourCamRect, new Vector2(0.5f, 0.5f));
        yield return new WaitForSeconds(1.5f);

        foreach (string line in hisLines)
            yield return PartnerSays(line);

        yield return new WaitForSeconds(2f);

        // 5. meteen zwart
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

    // eerst "Stranger is typing", dan het bericht
    IEnumerator PartnerSays(string line)
    {
        chat.typingIndicatorCover.SetActive(false);
        yield return new WaitForSeconds(Random.Range(1.0f, 1.6f));
        chat.typingIndicatorCover.SetActive(true);
        chat.AppendToChatLog("Partner", line);
        yield return new WaitForSeconds(0.6f);
    }

    // de eindtekst letter voor letter laten verschijnen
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
