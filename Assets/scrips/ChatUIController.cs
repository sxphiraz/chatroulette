using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

// Het hart van het spel: speelt het gesprek af, node voor node.
// - zijn berichten verschijnen met een "typing..." indicator ervoor
// - haar berichten typ je zelf (elke toets = volgende letters, Enter = versturen)
// - bij een keuze-node komen er knoppen, en sommige keuzes starten een einde
public class ChatUIController : MonoBehaviour
{
    // ======================== INSTELLINGEN (Inspector) ========================

    [Header("Chatlog")]
    public TMP_Text chatLogText;
    public ScrollRect chatScrollRect;

    [Header("Typ-indicator (het plaatje dat 'Stranger is typing' afdekt)")]
    public GameObject typingIndicatorCover;

    [Header("Invoerbalk (waar haar getypte tekst staat)")]
    public TMP_Text inputDisplayText;

    [Header("Keuzeknoppen")]
    public Transform choiceButtonParent;
    public GameObject choiceButtonPrefab;
    public GameObject choicePromptText;

    [Header("Begin van het gesprek")]
    public DialogueNode startNode;

    [Header("Eindes (gekoppeld in de Inspector)")]
    public UnityEvent onCloseChatEnding;
    public UnityEvent onContinueEnding;
    public UnityEvent onReportSuccess;
    public UnityEvent onReportWeak;
    public UnityEvent onTellSomeone;
    public int proofNeeded = 2;

    [Header("Haar antwoorden zelf typen")]
    public bool typeWithKeys = true;
    public int lettersPerKey = 2;

    [Header("Hem negeren (hij stuurt berichtjes als je niks doet)")]
    public float ignoreDelay = 12f;
    public string[] ignoreLines = { "??", "hello?", "{name}??", "u still there", "dont ignore me" };

    [Header("Na de bunny plush-zin raakt zij in paniek")]
    public float scaredTypoMultiplier = 3f;  // veel meer typfouten
    public float scaredShake = 3f;           // zoveel pixels trilt de invoerbalk

    [Header("Typgevoel")]
    [Range(0f, 0.3f)] public float minCharDelay = 0.03f;
    [Range(0f, 0.3f)] public float maxCharDelay = 0.08f;
    [Range(0f, 1f)] public float typoChance = 0.08f;

    [Header("Enge camera-effecten")]
    public Image partnerFeedImage;
    public Sprite partnerRedTintSprite;

    [Header("Geluid")]
    public ChatAudio chatAudio;

    [Header("Bewijs")]
    public EvidenceCapture evidenceCapture;
    public float evidenceWindowSeconds = 6f;

    // ======================== BERICHTEN VOOR ANDERE SCRIPTS ========================

    // gaat af als er een nieuwe node begint (de Next-knop luistert hiernaar)
    public System.Action<DialogueNode> OnNodeStarted;

    // gaat af als een gesprek ophoudt (geen keuzes en geen volgende node), voor de bonus
    public System.Action OnConversationEnded;

    // ======================== INTERNE VARIABELEN ========================

    bool scared = false;                // wordt true na de bunny plush-zin
    Color feedBeforeDisconnect;         // zijn webcamkleur voordat hij "disconnect"

    bool waitingForPlayer = false;      // wachten we op de speler? (voor het negeren)
    bool nudging = false;               // is hij nu een "??" aan het sturen?
    float idleSince;                    // sinds wanneer doet de speler niks
    int nudgesSent = 0;

    // ======================== STARTEN ========================

    void Start()
    {
        typingIndicatorCover.SetActive(true);
    }

    // een nieuw potje: alles resetten en bij de eerste node beginnen
    public void BeginDialogue()
    {
        GameState.Reset();
        EndingTracker.ApplyMemoryFlags();   // hij onthoudt hoe je vorige potje eindigde
        PlayNode(startNode);
    }

    // beginnen bij een willekeurige node (de vreemden-bonus gebruikt dit)
    public void BeginDialogue(DialogueNode node)
    {
        PlayNode(node);
    }

    // stopt het gesprek precies waar het is (als je hem skipt)
    public void StopChat()
    {
        StopWaiting();
        StopAllCoroutines();
        ClearChoices();
        if (chatAudio != null) chatAudio.StopTyping();
        typingIndicatorCover.SetActive(true);
        inputDisplayText.text = "";
    }

    // ======================== EEN NODE AFSPELEN ========================

    void PlayNode(DialogueNode node)
    {
        if (node == null) return;
        if (OnNodeStarted != null) OnNodeStarted(node);
        ClearChoices();

        // een nieuw persoon aan de andere kant (bonus)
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
        else    // zij zelf (You) of het systeem
        {
            if (hasBurst)
                StartCoroutine(PlayYouBurst(node));
            else
                StartCoroutine(PlayYouSingleLine(node));
        }
    }

    // ======================== ZIJN BERICHTEN ========================

    IEnumerator PlayPartnerBurst(DialogueNode node)
    {
        string[] messages = (node.burstMessages != null && node.burstMessages.Length > 0)
            ? node.burstMessages
            : new string[] { node.text };

        // staat er ergens in deze node een [ss]-tag?
        bool hasMarker = false;
        foreach (string m in messages)
            if (m.StartsWith("[ss]")) hasMarker = true;

        for (int i = 0; i < messages.Length; i++)
        {
            string msg = messages[i];

            // [if:Flag] of [if:!Flag] = hij zegt deze zin alleen als dat klopt
            if (msg.StartsWith("[if:"))
            {
                int end = msg.IndexOf(']');
                string condition = msg.Substring(4, end - 4);
                msg = msg.Substring(end + 1);
                if (!GameState.Check(condition)) continue;
            }

            // [sys] = een systeembericht, zoals ">stranger has disconnected"
            if (msg.StartsWith("[sys]"))
            {
                yield return StartCoroutine(SystemLine(msg.Substring(5)));
                continue;
            }

            bool evidenceLine = msg.StartsWith("[ss]");
            if (evidenceLine) msg = msg.Substring(4);

            // geen [ss]-tag? dan is de laatste zin van een bewijs-node de bewijszin
            if (!hasMarker && node.evidenceWorthy && i == messages.Length - 1)
                evidenceLine = true;

            // "Stranger is typing..." laten zien. Als zij bang is typt hij sneller
            typingIndicatorCover.SetActive(false);
            if (scared)
                yield return new WaitForSeconds(Random.Range(0.4f, 0.8f));
            else
                yield return new WaitForSeconds(Random.Range(1.0f, 1.8f));
            typingIndicatorCover.SetActive(true);

            AppendToChatLog("Partner", msg);

            // het enge moment: zijn webcam wordt rood, de muziek verandert, zij raakt in paniek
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

            // enge zin: zijn beeld hapert even
            if (evidenceLine)
                StartCoroutine(GlitchFeed());

            // even pauzeren zodat zij een screenshot kan maken
            if (evidenceLine && evidenceCapture != null)
            {
                evidenceCapture.OpenWindow(evidenceWindowSeconds);
                while (evidenceCapture.WindowOpen) yield return null;
                yield return new WaitForSeconds(0.4f);
            }
        }

        AfterNodeFinished(node);
    }

    // systeemberichten (geen "Partner:" ervoor en geen typ-indicator)
    IEnumerator SystemLine(string text)
    {
        yield return new WaitForSeconds(1.5f);
        chatLogText.text += "\n>" + GameState.Fill(text);
        StartCoroutine(ScrollToBottomNextFrame());

        if (partnerFeedImage == null) yield break;

        if (text.Contains("disconnected"))
        {
            // zijn beeld wordt zwart... even opluchting
            feedBeforeDisconnect = partnerFeedImage.color;
            partnerFeedImage.color = Color.black;
            yield return new WaitForSeconds(2.5f);
        }
        else if (text.Contains("reconnected"))
        {
            // ...en hij is terug
            partnerFeedImage.color = feedBeforeDisconnect;
            yield return StartCoroutine(GlitchFeed());
        }
    }

    // zijn webcam flikkert een paar keer zwart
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

    // ======================== HAAR BERICHTEN ========================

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

    // één zin van haar: de speler typt hem zelf, of hij typt zichzelf (als typeWithKeys uit staat)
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

        // grijze hint tot de eerste toets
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
            // als zij bang is trilt de invoerbalk tijdens het typen
            if (scared && Time.time - lastKeyTime < 0.3f)
                inputRect.anchoredPosition = inputStartPos + Random.insideUnitCircle * scaredShake;
            else
                inputRect.anchoredPosition = inputStartPos;

            // het typgeluid stopt als je even geen toets indrukt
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

                // elke toets typt de volgende paar letters
                for (int k = 0; k < lettersPerKey && i < target.Length; k++)
                {
                    char ch = target[i];

                    // soms raakt zij de toets ernaast, en verbetert het meteen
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

        // klaar met typen, Enter om te versturen
        inputDisplayText.text = current + "<color=#888888>   [enter]</color>";
        while (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
            yield return null;
    }

    // de oude manier: na één toets typt de zin zichzelf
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
                current.Length -= 1;    // backspace
                inputDisplayText.text = current.ToString();
                yield return new WaitForSeconds(0.1f);
            }

            current.Append(correctChar);
            inputDisplayText.text = current.ToString();
            yield return new WaitForSeconds(Random.Range(minCharDelay, maxCharDelay));
        }

        if (chatAudio != null) chatAudio.StopTyping();
    }

    // haar naam intypen (echt typen, met backspace en Enter)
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

            // knipperende cursor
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

    // meer typfouten als zij bang is
    float CurrentTypoChance()
    {
        return scared ? Mathf.Min(typoChance * scaredTypoMultiplier, 0.6f) : typoChance;
    }

    // een toets op het toetsenbord (geen muisklik)
    bool KeyPressed()
    {
        return Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2);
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

    // een letter die op een QWERTY-toetsenbord naast de goede letter zit, zodat typfouten echt lijken
    char RandomNearbyLetter(char correctChar)
    {
        string[] rows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
        char lower = char.ToLower(correctChar);

        for (int r = 0; r < rows.Length; r++)
        {
            int idx = rows[r].IndexOf(lower);
            if (idx < 0) continue;

            // de buur links of rechts op dezelfde rij
            int offset = Random.value < 0.5f ? -1 : 1;
            int newIdx = idx + offset;
            if (newIdx < 0 || newIdx >= rows[r].Length) newIdx = idx - offset;
            return rows[r][newIdx];
        }
        return correctChar;
    }

    // ======================== HEM NEGEREN ========================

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
        // elke toets of klik telt als "iets doen"
        if (KeyPressed() || Input.GetMouseButtonDown(0))
            idleSince = Time.time;

        // te lang niks gedaan? dan stuurt hij een berichtje
        if (waitingForPlayer && !nudging && nudgesSent < ignoreLines.Length && Time.time - idleSince > ignoreDelay)
            StartCoroutine(SendNudge());
    }

    IEnumerator SendNudge()
    {
        nudging = true;
        typingIndicatorCover.SetActive(false);
        yield return new WaitForSeconds(1.2f);
        typingIndicatorCover.SetActive(true);

        // alleen sturen als je nog steeds niks hebt gedaan
        if (waitingForPlayer)
        {
            AppendToChatLog("Partner", ignoreLines[nudgesSent]);
            nudgesSent++;
            StartCoroutine(GlitchFeed());
        }

        idleSince = Time.time;
        nudging = false;
    }

    // ======================== CHATLOG ========================

    public void AppendToChatLog(string speakerLabel, string line)
    {
        chatLogText.text += "\n" + speakerLabel + ": " + GameState.Fill(line);
        StartCoroutine(ScrollToBottomNextFrame());
    }

    // naar beneden scrollen zodat het nieuwste bericht te zien is
    IEnumerator ScrollToBottomNextFrame()
    {
        yield return new WaitForEndOfFrame();
        LayoutRebuilder.ForceRebuildLayoutImmediate(chatScrollRect.content);

        if (chatScrollRect.content.rect.height > chatScrollRect.viewport.rect.height)
            chatScrollRect.verticalNormalizedPosition = 0f;
        else
            chatScrollRect.verticalNormalizedPosition = 1f;
    }

    // ======================== NA EEN NODE ========================

    void AfterNodeFinished(DialogueNode node)
    {
        // staat de screenshotknop nog aan? dan eerst wachten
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

    // keuzes laten zien, door naar de volgende node, of het gesprek is klaar
    void ContinueAfterNode(DialogueNode node)
    {
        if (node.isChoiceNode)
            ShowChoices(node);
        else if (node.nextNode != null)
            PlayNode(node.nextNode);
        else if (OnConversationEnded != null)
            OnConversationEnded();
    }

    // ======================== KEUZES ========================

    void ShowChoices(DialogueNode node)
    {
        if (choiceButtonPrefab == null || choiceButtonParent == null)
        {
            Debug.LogWarning("Keuzeknoppen zijn nog niet ingesteld, keuze wordt overgeslagen.");
            return;
        }

        choiceButtonParent.gameObject.SetActive(true);

        if (choicePromptText != null) choicePromptText.SetActive(true);

        // voor elke keuze een knop maken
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

            // bij een einde de enge muziek laten wegvallen
            if (choice.isCloseChatChoice || choice.isContinueChoice || choice.isReportChoice)
                chatAudio.StopEerie();
        }

        // wat deze keuze onthoudt
        GameState.SetFlag(choice.setFlag);
        GameState.AddSuspicion(choice.suspicionChange);
        if (!string.IsNullOrEmpty(choice.storeKey))
            GameState.SetValue(choice.storeKey, choice.storeValue);

        ClearChoices();
        if (!choice.hideFromChatLog)
            AppendToChatLog("You", choice.choiceText);

        // rapporteren: genoeg bewijs = banned, een beetje = niet genoeg, niks = stalker-einde
        if (choice.isReportChoice)
        {
            int proof = GameState.Evidence;
            Debug.Log("[Rapporteren] bewijs = " + proof + ", nodig = " + proofNeeded);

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

        // gewone keuze: door naar de volgende node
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
