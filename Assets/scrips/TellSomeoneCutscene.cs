using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// "text someone" ending: her phone slides up, she picks mom or bestie and texts them.
// safe or too late depends on the connection meter (GameState.Suspicion).
// ChatUIController.onTellSomeone -> Play
public class TellSomeoneCutscene : MonoBehaviour
{
    [Header("Other scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;

    [Header("Phone")]
    public Image backdrop;                // black fade behind the phone
    [Range(0f, 1f)] public float backdropAlpha = 0.8f;
    public RectTransform phone;
    public GameObject contactsPage;
    public Button momButton;
    public Button bestieButton;
    public GameObject threadPage;
    public TMP_Text threadTitle;
    public RectTransform messageView;     // the area with the mask
    public RectTransform messageContent;  // bubbles go in here
    public TMP_FontAsset bubbleFont;
    public TMP_Text phoneClock;           // shows the player's real time

    [Header("Notification banner (his messages pop up on her phone)")]
    public RectTransform banner;
    public TMP_Text bannerText;
    public float bannerShownY = -8f;
    public float bannerHiddenY = 120f;

    [Header("Ending screen")]
    public GameObject endingScreen;
    public TMP_Text endingText;
    public AudioSource endSting;          // knock at the end of "too late"

    [Header("Who keeps u safe (connection meter has to be this or lower)")]
    public int momSafeMax = 5;
    public int bestieSafeMax = 3;

    [Header("Her texts")]
    public string[] herLines = { "theres this guy on chatroulette", "he knows whats on my desk", "i never showed him my room", "im scared" };

    [Header("Him in the chat while she texts")]
    public string[] hisLinesWhileTexting = { "{name}?", "who r u texting" };

    [Header("Replies")]
    public string[] momReply = { "WHAT", "close the laptop right now", "im coming upstairs" };
    public string[] bestieReply = { "wait what", "ok thats actually scary", "block him and call me" };

    [Header("Too late: texts from the unknown number")]
    public string[] unknownLinesMom = { "hi {name} :)", "tell ur mom i said hi" };
    public string[] unknownLinesBestie = { "hi {name} :)", "tell ur bestie i said hi" };

    [Header("Ending text")]
    [TextArea] public string safeTextMom = "mom sat with u until u fell asleep.\n\nthe laptop stayed closed.\nhe never found u.";
    [TextArea] public string safeTextBestie = "ur bestie stayed on call with u all night.\n\nu deleted chatroulette.\nhe never found u.";
    [TextArea] public string tooLateText = "u told them everything.\n\nbut u already told him enough.";

    [Header("Timing")]
    public float endingTypeSpeed = 0.06f;

    Color myBubble = new Color(0.2f, 0.55f, 1f);
    Color theirBubble = new Color(0.86f, 0.86f, 0.89f);

    int chosen = -1; // 0 = mom, 1 = bestie
    float nextY = 0f;
    List<GameObject> bubbles = new List<GameObject>();
    Vector2 phoneShownPos;

    void Awake()
    {
        phoneShownPos = phone.anchoredPosition;
        momButton.onClick.AddListener(() => Pick(0));
        bestieButton.onClick.AddListener(() => Pick(1));
    }

    public void Play()
    {
        StartCoroutine(Run());
    }

    void Pick(int who)
    {
        chosen = who;
    }

    IEnumerator Run()
    {
        // 1. everything fades dark, then the phone slides up in the middle
        chosen = -1;
        if (phoneClock != null) phoneClock.text = GameState.Fill("{time}");
        contactsPage.SetActive(true);
        threadPage.SetActive(false);
        ClearBubbles();
        backdrop.gameObject.SetActive(true);
        yield return FadeBackdrop(0f, backdropAlpha, 0.5f);
        yield return SlidePhone(phoneShownPos + new Vector2(0f, -900f), phoneShownPos, 0.45f);

        // 2. wait for the player to pick mom or bestie
        while (chosen < 0)
            yield return null;

        bool mom = chosen == 0;
        if (chatAudio != null) chatAudio.PlayClick();
        contactsPage.SetActive(false);
        threadPage.SetActive(true);
        threadTitle.text = mom ? "mom" : "bestie";
        yield return new WaitForSeconds(0.6f);

        // 3. she texts them
        foreach (string line in herLines)
        {
            if (chatAudio != null) chatAudio.StartTyping();
            yield return new WaitForSeconds(0.5f + line.Length * 0.03f);
            if (chatAudio != null) chatAudio.StopTyping();
            AddBubble(line, true);
            yield return new WaitForSeconds(0.4f);
        }

        // 4. he notices (he can see her on camera...) and it pops up on her phone
        yield return new WaitForSeconds(0.8f);
        foreach (string line in hisLinesWhileTexting)
        {
            chat.AppendToChatLog("Partner", line);
            yield return ShowBanner(line);
            yield return new WaitForSeconds(0.3f);
        }

        // 5. they reply
        string[] reply = mom ? momReply : bestieReply;
        foreach (string line in reply)
        {
            AddBubble("...", false);
            yield return new WaitForSeconds(1.1f);
            RemoveLastBubble();
            AddBubble(line, false);
            if (chatAudio != null) chatAudio.PlayClick();
            yield return new WaitForSeconds(0.7f);
        }

        // 6. safe or too late?
        int safeMax = mom ? momSafeMax : bestieSafeMax;
        bool safe = GameState.Suspicion <= safeMax;
        Debug.Log("[TellSomeone] meter = " + GameState.Suspicion + ", safe if <= " + safeMax + " -> " + (safe ? "SAFE" : "TOO LATE"));

        if (safe)
            yield return SafeEnd(mom);
        else
            yield return TooLateEnd(mom);
    }

    IEnumerator SafeEnd(bool mom)
    {
        chat.AppendToChatLog("Partner", "dont ignore me");
        yield return ShowBanner("dont ignore me");
        yield return new WaitForSeconds(0.5f);

        // the laptop closes: straight to black
        if (chatAudio != null)
        {
            chatAudio.PlayClick();
            chatAudio.StopEerie();
        }
        ShowEndingScreen("");
        phone.gameObject.SetActive(false);
        yield return new WaitForSeconds(2f);

        endingText.text = mom ? safeTextMom : safeTextBestie;
        yield return TypeEnding(endingText);
        EndingTracker.Record("tellSafe");
    }

    IEnumerator TooLateEnd(bool mom)
    {
        yield return new WaitForSeconds(1f);

        // new texts from a number she doesn't know
        if (chatAudio != null) chatAudio.PlayClick();
        yield return Shake(phone, 0.35f, 10f);
        ClearBubbles();
        threadTitle.text = "unknown number";
        yield return new WaitForSeconds(0.8f);

        string[] lines = mom ? unknownLinesMom : unknownLinesBestie;
        foreach (string line in lines)
        {
            AddBubble("...", false);
            yield return new WaitForSeconds(1.2f);
            RemoveLastBubble();
            AddBubble(line, false);
            if (chatAudio != null) chatAudio.PlayClick();
            yield return new WaitForSeconds(1.4f);
        }

        yield return new WaitForSeconds(1.2f);

        // hard cut to black
        if (chatAudio != null) chatAudio.StopEerie();
        ShowEndingScreen("");
        phone.gameObject.SetActive(false);
        yield return new WaitForSeconds(2f);

        endingText.text = tooLateText;
        yield return TypeEnding(endingText);
        EndingTracker.Record("tellTooLate");

        yield return new WaitForSeconds(2.5f);
        if (endSting != null && endSting.clip != null)
            endSting.Play();
    }

    // ---------- notification banner ----------

    IEnumerator ShowBanner(string msg)
    {
        bannerText.text = GameState.Fill(msg);
        banner.gameObject.SetActive(true);
        if (chatAudio != null) chatAudio.PlayClick();

        yield return SlideBanner(bannerHiddenY, bannerShownY, 0.25f);
        yield return new WaitForSeconds(1.6f);
        yield return SlideBanner(bannerShownY, bannerHiddenY, 0.25f);

        banner.gameObject.SetActive(false);
    }

    IEnumerator SlideBanner(float fromY, float toY, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k); // ease out
            banner.anchoredPosition = new Vector2(0f, Mathf.Lerp(fromY, toY, k));
            yield return null;
        }
        banner.anchoredPosition = new Vector2(0f, toY);
    }

    // ---------- phone bubbles ----------

    void AddBubble(string msg, bool mine)
    {
        msg = GameState.Fill(msg);
        float maxTextWidth = 250f;
        float padX = 14f;
        float padY = 8f;
        float areaWidth = messageContent.rect.width;

        GameObject bubble = new GameObject("bubble", typeof(RectTransform), typeof(Image));
        bubble.transform.SetParent(messageContent, false);
        bubble.GetComponent<Image>().color = mine ? myBubble : theirBubble;

        GameObject textObj = new GameObject("text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(bubble.transform, false);
        TextMeshProUGUI text = textObj.GetComponent<TextMeshProUGUI>();
        text.font = bubbleFont;
        text.fontSize = 30;
        text.color = mine ? Color.white : new Color(0.1f, 0.1f, 0.1f);
        text.text = msg;
        text.raycastTarget = false;

        // work out how big the bubble needs to be
        float width = Mathf.Min(text.GetPreferredValues(msg).x, maxTextWidth);
        float height = text.GetPreferredValues(msg, width, 0f).y;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(padX, padY);
        textRect.offsetMax = new Vector2(-padX, -padY);

        RectTransform rect = bubble.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(mine ? 1f : 0f, 1f);
        rect.anchorMax = rect.anchorMin;
        rect.pivot = new Vector2(mine ? 1f : 0f, 1f);
        rect.sizeDelta = new Vector2(width + padX * 2f, height + padY * 2f);
        rect.anchoredPosition = new Vector2(mine ? -12f : 12f, -nextY);

        nextY += rect.sizeDelta.y + 10f;
        bubbles.Add(bubble);
        ScrollToBottom();
    }

    void RemoveLastBubble()
    {
        if (bubbles.Count == 0) return;
        GameObject last = bubbles[bubbles.Count - 1];
        nextY -= last.GetComponent<RectTransform>().sizeDelta.y + 10f;
        bubbles.RemoveAt(bubbles.Count - 1);
        Destroy(last);
        ScrollToBottom();
    }

    void ClearBubbles()
    {
        foreach (GameObject b in bubbles)
            Destroy(b);
        bubbles.Clear();
        nextY = 12f;
        ScrollToBottom();
    }

    void ScrollToBottom()
    {
        // if the messages are taller than the screen, push them up
        float overflow = Mathf.Max(0f, nextY - messageView.rect.height);
        messageContent.anchoredPosition = new Vector2(0f, overflow);
    }

    // ---------- helpers ----------

    void ShowEndingScreen(string text)
    {
        endingText.text = text;
        endingText.maxVisibleCharacters = 0;
        endingScreen.SetActive(true);
        backdrop.gameObject.SetActive(false); // it sits above the ending screen, so hide it
    }

    IEnumerator FadeBackdrop(float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            backdrop.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        backdrop.color = new Color(0f, 0f, 0f, to);
    }

    IEnumerator TypeEnding(TMP_Text text)
    {
        text.text = GameState.Fill(text.text);
        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        for (int i = 1; i <= total; i++)
        {
            text.maxVisibleCharacters = i;
            bool newLine = text.textInfo.characterInfo[i - 1].character == '\n';
            yield return new WaitForSeconds(newLine ? 0.7f : endingTypeSpeed);
        }
    }

    IEnumerator SlidePhone(Vector2 from, Vector2 to, float time)
    {
        phone.gameObject.SetActive(true);
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k); // ease out
            phone.anchoredPosition = Vector2.Lerp(from, to, k);
            yield return null;
        }
        phone.anchoredPosition = to;
    }

    IEnumerator Shake(RectTransform target, float time, float strength)
    {
        Vector2 start = target.anchoredPosition;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            target.anchoredPosition = start + Random.insideUnitCircle * strength;
            yield return null;
        }
        target.anchoredPosition = start;
    }
}
