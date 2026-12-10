using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class ChatUIController : MonoBehaviour
{
    [Header("Chat log")]
    public TMP_Text chatLogText;
    public ScrollRect chatScrollRect;

    [Header("Typing indicator (the 'cover' image you made)")]
    public GameObject typingIndicatorCover;

    [Header("Input strip (where typewriter/typos play)")]
    public TMP_Text inputDisplayText;

    [Header("Choice buttons")]
    public Transform choiceButtonParent;
    public GameObject choiceButtonPrefab;
    public GameObject choicePromptText;

    [Header("Flow")]
    public DialogueNode startNode;

    [Header("Ending hooks (wire these in the Inspector later)")]
    public UnityEvent onCloseChatEnding;
    public UnityEvent onContinueEnding;
    public UnityEvent onReportSuccess;
    public UnityEvent onReportWeak;
    public UnityEvent onTellSomeone;
    public int proofNeeded = 2;

    [Header("Typing her replies with ur own keys")]
    public bool typeWithKeys = true;
    public int lettersPerKey = 2;

    [Header("Ignoring him (he nudges u if u do nothing)")]
    public float ignoreDelay = 12f;
    public string[] ignoreLines = { "??", "hello?", "{name}??", "u still there", "dont ignore me" };
    [Header("After the bunny plush line she panics")]
    public float scaredTypoMultiplier = 3f;  // way more typos
    public float scaredShake = 3f;           // the input bar shakes this many pixels
    bool scared = false;
    Color feedBeforeDisconnect;

    bool waitingForPlayer = false;
    bool nudging = false;
    float idleSince;
    int nudgesSent = 0;

    [Header("Typing feel")]
    [Range(0f, 0.3f)] public float minCharDelay = 0.03f;
    [Range(0f, 0.3f)] public float maxCharDelay = 0.08f;
    [Range(0f, 1f)] public float typoChance = 0.08f;

    [Header("Creepy camera effect")]
    public Image partnerFeedImage;
    public Sprite partnerRedTintSprite;

    [Header("Audio")]
    public ChatAudio chatAudio;

    [Header("Evidence")]
    public EvidenceCapture evidenceCapture;
    public float evidenceWindowSeconds = 6f;    void Start()
    {
        typingIndicatorCover.SetActive(true);
    }

    public void BeginDialogue()
    {
        GameState.Reset();
        EndingTracker.ApplyMemoryFlags(); // he remembers ur last run
        PlayNode(startNode);
    }

    // start talking from any node (the stranger bonus uses this)
    public void BeginDialogue(DialogueNode node)
    {
        PlayNode(node);
    }

    // fires when a conversation runs out (no choices and no next node)
    public System.Action OnConversationEnded;

    // main

    // other scripts can listen for "a new node just started" (the next button uses this)
    public System.Action<DialogueNode> OnNodeStarted;

    // stops the whole conversation right where it is (used when u skip him)
    public void StopChat()
    {
        StopWaiting();
        StopAllCoroutines();
        ClearChoices();
        if (chatAudio != null) chatAudio.StopTyping();
        typingIndicatorCover.SetActive(true);
        inputDisplayText.text = "";
    }

    void PlayNode(DialogueNode node)
    {
        if (node == null) return;
        if (OnNodeStarted != null) OnNodeStarted(node);
        ClearChoices();

        // new person on the other side
        if (node.partnerSprite != null && partnerFeedImage != null)
        {
            partnerFeedImage.sprite = node.partnerSprite;
            partnerFeedImage.color = Color.white;
        }

        if (node.isTextInputNode)
        {
            StartCoroutine(PlayTextInput(node));
            return;
        }

        bool hasBurst = node.burstMessages != null && node.burstMessages.Length > 0;

        if (node.speaker == DialogueNode.Speaker.Partner)
        {
            StartCoroutine(PlayPartnerBurst(node));
        }
        else // You (player) or System
        {
            if (hasBurst)
                StartCoroutine(PlayYouBurst(node));
            else
                StartCoroutine(PlayYouSingleLine(node));
        }
    }

    // his messages

    IEnumerator PlayPartnerBurst(DialogueNode node)
    {
        string[] messages = (node.burstMessages != null && node.burstMessages.Length > 0)
            ? node.burstMessages
            : new string[] { node.text };

        // does this node have a [ss] marker anywhere?
        bool hasMarker = false;
        foreach (string m in messages)
            if (m.StartsWith("[ss]")) hasMarker = true;

        for (int i = 0; i < messages.Length; i++)
        {
            string msg = messages[i];

            // [if:Flag] or [if:!Flag] at the start = he only says this line if that's true
            if (msg.StartsWith("[if:"))
            {
                int end = msg.IndexOf(']');
                string condition = msg.Substring(4, end - 4);
                msg = msg.Substring(end + 1);
                if (!GameState.Check(condition)) continue;
            }

            // [sys] at the start = a system message like ">stranger has disconnected"
            if (msg.StartsWith("[sys]"))
            {
                yield return StartCoroutine(SystemLine(msg.Substring(5)));
                continue;
            }

            bool evidenceLine = msg.StartsWith("[ss]");
            if (evidenceLine) msg = msg.Substring(4);

            // no marker? then the last line of a ticked node is the evidence line
            if (!hasMarker && node.evidenceWorthy && i == messages.Length - 1)
                evidenceLine = true;

            // once she's scared he types faster, like he won't let up
            typingIndicatorCover.SetActive(false);
            if (scared)
                yield return new WaitForSeconds(Random.Range(0.4f, 0.8f));
            else
                yield return new WaitForSeconds(Random.Range(1.0f, 1.8f));
            typingIndicatorCover.SetActive(true);

            AppendToChatLog("Partner", msg);

            if (msg.Contains("bunny plush"))
            {
                if (partnerFeedImage != null && partnerRedTintSprite != null)
                {
                    partnerFeedImage.sprite = partnerRedTintSprite;
                    partnerFeedImage.color = Color.white;
                }
                if (chatAudio != null) chatAudio.TriggerCreepyPhase();
                scared = true;
            }

            yield return new WaitForSeconds(0.3f);

            // creepy line: his feed glitches
            if (evidenceLine)
                StartCoroutine(GlitchFeed());

            // stop here so she can take the screenshot
            if (evidenceLine && evidenceCapture != null)
            {
                evidenceCapture.OpenWindow(evidenceWindowSeconds);
                while (evidenceCapture.WindowOpen) yield return null;
                yield return new WaitForSeconds(0.4f);
            }
        }

        AfterNodeFinished(node);
    }
    // system lines (no "Partner:", no typing indicator)
    IEnumerator SystemLine(string text)
    {
        yield return new WaitForSeconds(1.5f);
        chatLogText.text += "\n>" + GameState.Fill(text);
        StartCoroutine(ScrollToBottomNextFrame());

        if (partnerFeedImage == null) yield break;

        if (text.Contains("disconnected"))
        {
            // his feed goes dark... a moment of relief
            feedBeforeDisconnect = partnerFeedImage.color;
            partnerFeedImage.color = Color.black;
            yield return new WaitForSeconds(2.5f);
        }
        else if (text.Contains("reconnected"))
        {
            // ...and he's back
            partnerFeedImage.color = feedBeforeDisconnect;
            yield return StartCoroutine(GlitchFeed());
        }
    }

    // her messages

    IEnumerator PlayYouSingleLine(DialogueNode node)
    {
        yield return StartCoroutine(TypeHerLine(node.text));
        AppendToChatLog("You", node.text);
        inputDisplayText.text = "";
        AfterNodeFinished(node);
    }

    IEnumerator PlayYouBurst(DialogueNode node)
    {
        foreach (string msg in node.burstMessages)
        {
            yield return StartCoroutine(TypeHerLine(msg));
            AppendToChatLog("You", msg);
            inputDisplayText.text = "";
            yield return new WaitForSeconds(0.3f);
        }
        AfterNodeFinished(node);
    }

    // her line: either the player types it with their own keys, or it types itself
    IEnumerator TypeHerLine(string target)
    {
        if (!typeWithKeys)
        {
            StartWaiting();
            yield return StartCoroutine(WaitForAnyKey());
            StopWaiting();
            yield return StartCoroutine(TypeWithTypos(target));
            yield break;
        }

        // grey hint until the first key
        inputDisplayText.text = "<color=#888888>type ur reply...</color>";
        StartWaiting();

        StringBuilder current = new StringBuilder();
        int i = 0;
        float lastKeyTime = -10f;
        bool soundOn = false;
        RectTransform inputRect = inputDisplayText.rectTransform;
        Vector2 inputStartPos = inputRect.anchoredPosition;

        while (i < target.Length)
        {
            // scared = her input bar shakes while she types
            if (scared && Time.time - lastKeyTime < 0.3f)
                inputRect.anchoredPosition = inputStartPos + Random.insideUnitCircle * scaredShake;
            else
                inputRect.anchoredPosition = inputStartPos;

            // typing sound keeps going while u keep pressing keys
            if (soundOn && Time.time - lastKeyTime > 0.3f)
            {
                if (chatAudio != null) chatAudio.StopTyping();
                soundOn = false;
            }

            if (KeyPressed())
            {
                StopWaiting();
                lastKeyTime = Time.time;
                if (!soundOn && chatAudio != null)
                {
                    chatAudio.StartTyping();
                    soundOn = true;
                }

                // each key press types the next few letters
                for (int k = 0; k < lettersPerKey && i < target.Length; k++)
                {
                    char ch = target[i];

                    // sometimes she hits the key next to it, then fixes it
                    if (i > 0 && char.IsLetter(ch) && Random.value < CurrentTypoChance())
                    {
                        current.Append(RandomNearbyLetter(ch));
                        inputDisplayText.text = current.ToString();
                        yield return new WaitForSeconds(0.12f);
                        current.Length -= 1;
                    }

                    current.Append(ch);
                    i++;
                }
                inputDisplayText.text = current.ToString();
            }
            yield return null;
        }

        if (soundOn && chatAudio != null) chatAudio.StopTyping();
        inputRect.anchoredPosition = inputStartPos;

        // done typing, press enter to send
        inputDisplayText.text = current + "<color=#888888>   [enter]</color>";
        while (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
            yield return null;
    }

    // more typos when she's scared
    float CurrentTypoChance()
    {
        return scared ? Mathf.Min(typoChance * scaredTypoMultiplier, 0.6f) : typoChance;
    }

    // a key on the keyboard (not a mouse click)
    bool KeyPressed()
    {
        return Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);
    }

    // ---------- ignoring him ----------

    void StartWaiting()
    {
        waitingForPlayer = true;
        idleSince = Time.time;
    }

    void StopWaiting()
    {
        waitingForPlayer = false;
    }

    void Update()
    {
        if (KeyPressed() || Input.GetMouseButtonDown(0))
            idleSince = Time.time;

        if (waitingForPlayer && !nudging && nudgesSent < ignoreLines.Length && Time.time - idleSince > ignoreDelay)
            StartCoroutine(SendNudge());
    }

    IEnumerator SendNudge()
    {
        nudging = true;
        typingIndicatorCover.SetActive(false);
        yield return new WaitForSeconds(1.2f);
        typingIndicatorCover.SetActive(true);

        // only send it if u still haven't done anything
        if (waitingForPlayer)
        {
            AppendToChatLog("Partner", ignoreLines[nudgesSent]);
            nudgesSent++;
            StartCoroutine(GlitchFeed());
        }

        idleSince = Time.time;
        nudging = false;
    }

    // ---------- his feed glitching ----------

    IEnumerator GlitchFeed()
    {
        if (partnerFeedImage == null) yield break;

        Color normal = partnerFeedImage.color;
        int flickers = Random.Range(3, 6);
        for (int i = 0; i < flickers; i++)
        {
            partnerFeedImage.color = Color.black;
            yield return new WaitForSeconds(Random.Range(0.03f, 0.07f));
            partnerFeedImage.color = normal;
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
        }
        partnerFeedImage.color = normal;
    }

   IEnumerator PlayTextInput(DialogueNode node)
    {
        string typed = "";
        bool done = false;
        inputDisplayText.text = "";

        yield return null;
        StartWaiting();

        while (!done)
        {
            foreach (char c in Input.inputString)
            {
                StopWaiting();
                if (c == '\b')
                {
                    if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
                }
                else if (c == '\n' || c == '\r')
                {
                    done = true;
                    break;
                }
                else if (typed.Length < node.inputMaxLength &&
                         (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '.'))
                {
                    typed += c;
                }
            }

            string cursor = (Time.time % 1f < 0.5f) ? "_" : "";
            inputDisplayText.text = typed + cursor;
            yield return null;
        }

        string finalName = typed.Trim();
        if (finalName.Length == 0) finalName = node.inputFallback;

        GameState.SetValue(node.inputStoreKey, finalName);
        AppendToChatLog("You", finalName);
        inputDisplayText.text = "";
        yield return new WaitForSeconds(0.3f);
        AfterNodeFinished(node);
    }

    IEnumerator WaitForAnyKey()
    {
        yield return null;
        while (!Input.anyKeyDown || Input.GetMouseButtonDown(0))
        {
            yield return null;
        }
        yield return new WaitUntil(() => !Input.anyKey);
    }

    IEnumerator TypeWithTypos(string target)
{
    inputDisplayText.text = "";
    StringBuilder current = new StringBuilder();

    if (chatAudio != null) chatAudio.StartTyping();

    for (int i = 0; i < target.Length; i++)
    {
        char correctChar = target[i];

        if (i > 0 && Random.value < CurrentTypoChance() && char.IsLetter(correctChar))
        {
            char wrongChar = RandomNearbyLetter(correctChar);
            current.Append(wrongChar);
            inputDisplayText.text = current.ToString();
            yield return new WaitForSeconds(Random.Range(0.08f, 0.15f));

            yield return new WaitForSeconds(0.15f);
            current.Length -= 1; // backspace
            inputDisplayText.text = current.ToString();
            yield return new WaitForSeconds(0.1f);
        }

        current.Append(correctChar);
        inputDisplayText.text = current.ToString();
        yield return new WaitForSeconds(Random.Range(minCharDelay, maxCharDelay));
    }

    if (chatAudio != null) chatAudio.StopTyping();
}

    char RandomNearbyLetter(char correctChar)
    {
        // a key that's right next to it on a QWERTY keyboard, so typos look real
        string[] rows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
        char lower = char.ToLower(correctChar);

        for (int r = 0; r < rows.Length; r++)
        {
            int idx = rows[r].IndexOf(lower);
            if (idx < 0) continue;

            // left or right neighbour on the same row
            int offset = Random.value < 0.5f ? -1 : 1;
            int newIdx = idx + offset;
            if (newIdx < 0 || newIdx >= rows[r].Length) newIdx = idx - offset;
            return rows[r][newIdx];
        }
        return correctChar;
    }

    // chatlog and scrolling

    public void AppendToChatLog(string speakerLabel, string line)
    {
        chatLogText.text += "\n" + speakerLabel + ": " + GameState.Fill(line);
        StartCoroutine(ScrollToBottomNextFrame());
    }

    IEnumerator ScrollToBottomNextFrame()
    {
        yield return new WaitForEndOfFrame();
        LayoutRebuilder.ForceRebuildLayoutImmediate(chatScrollRect.content);

        if (chatScrollRect.content.rect.height > chatScrollRect.viewport.rect.height)
            chatScrollRect.verticalNormalizedPosition = 0f;
        else
            chatScrollRect.verticalNormalizedPosition = 1f;
    }

    // after nodes finish

   void AfterNodeFinished(DialogueNode node)
    {
        if (node.evidenceWorthy && evidenceCapture != null && evidenceCapture.WindowOpen)
        {
            StartCoroutine(WaitForEvidenceThenContinue(node));
            return;
        }
        ContinueAfterNode(node);
    }

    IEnumerator WaitForEvidenceThenContinue(DialogueNode node)
    {
        while (evidenceCapture.WindowOpen) yield return null;
        yield return new WaitForSeconds(0.3f);
        ContinueAfterNode(node);
    }

    void ContinueAfterNode(DialogueNode node)
    {
        if (node.isChoiceNode)
            ShowChoices(node);
        else if (node.nextNode != null)
            PlayNode(node.nextNode);
        else if (OnConversationEnded != null)
            OnConversationEnded();
    }

    // choices

    void ShowChoices(DialogueNode node)
    {
        if (choiceButtonPrefab == null || choiceButtonParent == null)
        {
            Debug.LogWarning("Choice buttons not set up yet — skipping for now.");
            return;
        }

        choiceButtonParent.gameObject.SetActive(true);

        if (choicePromptText != null) choicePromptText.SetActive(true);

        foreach (ChoiceOption choice in node.choices)
        {
            GameObject btnObj = Instantiate(choiceButtonPrefab, choiceButtonParent);
            TMP_Text label = btnObj.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = GameState.Fill(choice.choiceText);

            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => OnChoicePicked(choice));
        }

        StartWaiting();
    }

    void OnChoicePicked(ChoiceOption choice)
    {
        StopWaiting();
        if (chatAudio != null)
        {
            chatAudio.PlayClick();

           if (choice.isCloseChatChoice || choice.isContinueChoice || choice.isReportChoice)
                chatAudio.StopEerie();
        }

       GameState.SetFlag(choice.setFlag);
        GameState.AddSuspicion(choice.suspicionChange);
        if (!string.IsNullOrEmpty(choice.storeKey))
            GameState.SetValue(choice.storeKey, choice.storeValue);

        ClearChoices();
        if (!choice.hideFromChatLog)
            AppendToChatLog("You", choice.choiceText);

        if (choice.isReportChoice)
        {
            int proof = GameState.Evidence;
            Debug.Log("[Report] proof = " + proof + ", needed = " + proofNeeded);

            if (proof >= proofNeeded)
                onReportSuccess.Invoke();
            else if (proof >= 1)
                onReportWeak.Invoke();
            else
                onContinueEnding.Invoke();
            return;
        }

        if (choice.isTellSomeoneChoice)
        {
            onTellSomeone.Invoke();
            return;
        }

        if (choice.isCloseChatChoice)
        {
            onCloseChatEnding.Invoke();
            return;
        }
        if (choice.isContinueChoice)
        {
            onContinueEnding.Invoke();
            return;
        }
        if (choice.leadsTo != null)
            PlayNode(choice.leadsTo);
    }

    void ClearChoices()
    {
        if (choiceButtonParent == null) return;

        foreach (Transform child in choiceButtonParent)
        {
            if (child.gameObject != choicePromptText)
                Destroy(child.gameObject);
        }

        if (choicePromptText != null) choicePromptText.SetActive(false);

        choiceButtonParent.gameObject.SetActive(false);
    }
}