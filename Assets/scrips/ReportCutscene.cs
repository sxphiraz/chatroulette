using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// De cutscene als je hem rapporteert: een "report user"-venster, je screenshots gaan erin,
// de reden typt zichzelf, je drukt op submit, en dan:
// - genoeg bewijs  -> "banned"
// - te weinig      -> "not enough proof"
// Gekoppeld in de Inspector:
// ChatUIController.onReportSuccess -> PlaySuccess
// ChatUIController.onReportWeak    -> PlayWeak
public class ReportCutscene : MonoBehaviour
{
    [Header("Andere scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;
    public EvidenceCapture evidenceCapture;     // alleen voor het screenshotgeluid

    [Header("Donkere laag + venster")]
    public Image darkOverlay;
    public RectTransform popup;
    public CanvasGroup popupGroup;
    public Image popupFlash;

    [Header("Onderdelen van het venster")]
    public RectTransform thumbRow;
    public TMP_Text proofText;
    public TMP_Text reasonText;
    public Image submitButton;
    public GameObject progressBar;
    public RectTransform progressFill;
    public Image progressFillImage;
    public TMP_Text statusText;

    [Header("Eindschermen")]
    public GameObject successScreen;
    public TMP_Text successText;
    public GameObject weakScreen;
    public TMP_Text weakText;
    public Image partnerFeed;

    [Header("Teksten")]
    [TextArea] public string reason = "he knows where i live.\nhe wont stop messaging me.";
    public string[] hisLinesWhileSending = { "?", "what are u doing", "{name}" };
    public string hisLineAfterFail = "nice try {name}";

    [Header("Geluid")]
    public AudioSource endSting;              // zacht geklop helemaal aan het eind van het goede einde
    [Range(0f, 1f)] public float endStingVolume = 0.35f;

    [Header("Timing")]
    public float reasonTypeSpeed = 0.05f;
    public float endingTypeSpeed = 0.06f;
    [Range(0f, 1f)] public float popupSeeThrough = 0.2f;   // hoe doorzichtig het venster wordt als hij typt

    Color blue = new Color(0.2f, 0.55f, 1f);
    Color red = new Color(0.85f, 0.15f, 0.15f);
    Color green = new Color(0.15f, 0.6f, 0.25f);

    public void PlaySuccess()
    {
        StartCoroutine(Run(true));
    }

    public void PlayWeak()
    {
        StartCoroutine(Run(false));
    }

    // de hele cutscene, stap voor stap
    IEnumerator Run(bool success)
    {
        ResetPopup();

        // 1. de chat wordt donkerder
        darkOverlay.gameObject.SetActive(true);
        yield return FadeAlpha(darkOverlay, 0f, 0.6f, 0.6f);

        // 2. het venster springt in beeld
        yield return PopIn();
        yield return new WaitForSeconds(0.6f);

        // 3. alle screenshots erin
        yield return AttachScreenshots();
        yield return new WaitForSeconds(0.5f);

        // 4. de reden typt zichzelf
        yield return TypeReason();
        yield return new WaitForSeconds(0.6f);

        // 5. op submit drukken
        yield return PressSubmit();

        // 6. versturen... en hij merkt het
        yield return Sending(success);

        // 7. het einde splitst
        if (success)
            yield return SuccessEnd();
        else
            yield return WeakEnd();
    }

    // ---------- de stappen ----------

    void ResetPopup()
    {
        foreach (Transform child in thumbRow)
            Destroy(child.gameObject);

        proofText.text = "proof attached: 0";
        reasonText.text = "";
        submitButton.color = blue;
        progressBar.SetActive(false);
        statusText.gameObject.SetActive(false);
        progressFillImage.color = blue;
        SetBar(0f);
        popupFlash.color = new Color(1f, 1f, 1f, 0f);
        popup.gameObject.SetActive(false);
    }

    IEnumerator PopIn()
    {
        popup.gameObject.SetActive(true);
        if (chatAudio != null) chatAudio.PlayClick();

        float t = 0f;
        float time = 0.25f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k);   // eerst snel, dan langzaam (ease out)
            popup.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            popupGroup.alpha = k;
            yield return null;
        }
        popup.localScale = Vector3.one;
        popupGroup.alpha = 1f;
    }

    IEnumerator AttachScreenshots()
    {
        int count = GameState.Evidence;

        // de plaatjes kleiner maken als het er veel zijn
        float rowWidth = thumbRow.rect.width;
        float spacing = 16f;
        float width = Mathf.Min(200f, (rowWidth - spacing * (count - 1)) / Mathf.Max(count, 1));
        float height = width * 0.79f;

        for (int i = 0; i < count; i++)
        {
            GameObject thumb = new GameObject("shot" + (i + 1), typeof(RectTransform), typeof(RawImage), typeof(Outline));
            thumb.transform.SetParent(thumbRow, false);
            RectTransform rt = thumb.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);

            RawImage raw = thumb.GetComponent<RawImage>();
            if (i < GameState.Shots.Count && GameState.Shots[i] != null)
                raw.texture = GameState.Shots[i];
            else
                raw.color = new Color(0.75f, 0.75f, 0.75f);   // geen foto bewaard: grijs vakje

            thumb.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);

            PlayShutter();
            StartCoroutine(FlashPopup());
            proofText.text = "proof attached: " + (i + 1);

            // erin "ploffen": groot -> normaal
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, t / 0.2f);
                yield return null;
            }
            rt.localScale = Vector3.one;

            yield return new WaitForSeconds(0.7f);
        }
    }

    IEnumerator TypeReason()
    {
        reasonText.text = GameState.Fill(reason);
        reasonText.maxVisibleCharacters = 0;
        if (chatAudio != null) chatAudio.StartTyping();

        for (int i = 1; i <= reasonText.text.Length; i++)
        {
            reasonText.maxVisibleCharacters = i;
            bool newLine = reasonText.text[i - 1] == '\n';
            yield return new WaitForSeconds(newLine ? 0.4f : reasonTypeSpeed);
        }

        if (chatAudio != null) chatAudio.StopTyping();
    }

    IEnumerator PressSubmit()
    {
        if (chatAudio != null) chatAudio.PlayClick();
        submitButton.color = blue * 0.7f;
        submitButton.rectTransform.localScale = Vector3.one * 0.92f;
        yield return new WaitForSeconds(0.15f);
        submitButton.color = blue;
        submitButton.rectTransform.localScale = Vector3.one;
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator Sending(bool success)
    {
        progressBar.SetActive(true);
        statusText.gameObject.SetActive(true);
        statusText.color = new Color(0.25f, 0.25f, 0.25f);
        statusText.text = "sending report...";

        yield return FillBar(0f, 0.7f, 2f);

        // de balk loopt vast en hij begint te typen in de chat achter het venster
        // (het venster wordt doorzichtig zodat je hem kunt lezen)
        yield return new WaitForSeconds(0.8f);
        yield return FadeGroup(popupGroup, 1f, popupSeeThrough, 0.3f);
        foreach (string line in hisLinesWhileSending)
        {
            if (chatAudio != null) chatAudio.StartTyping();
            yield return new WaitForSeconds(0.9f);
            if (chatAudio != null) chatAudio.StopTyping();
            chat.AppendToChatLog("Partner", line);
            yield return new WaitForSeconds(0.6f);
        }
        yield return new WaitForSeconds(0.4f);
        yield return FadeGroup(popupGroup, popupSeeThrough, 1f, 0.3f);

        if (success)
            yield return FillBar(0.7f, 1f, 0.8f);
        else
            yield return FillBar(0.7f, 0.93f, 1.4f);
    }

    IEnumerator SuccessEnd()
    {
        progressFillImage.color = green;
        statusText.color = green;
        statusText.text = "report sent. user banned.";
        if (chatAudio != null) chatAudio.PlayClick();

        yield return new WaitForSeconds(1f);

        // zijn camera valt uit
        yield return FadeGroup(popupGroup, 1f, popupSeeThrough, 0.3f);
        chat.AppendToChatLog("System", "stranger has disconnected.");
        yield return FadeColor(partnerFeed, partnerFeed.color, Color.black, 0.4f);

        yield return new WaitForSeconds(2f);

        // langzaam naar zwart
        yield return FadeAlpha(darkOverlay, 0.6f, 1f, 1.2f);
        popup.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);

        // het bureaublad verschijnt en de eindtekst typt zich
        successScreen.SetActive(true);
        successText.maxVisibleCharacters = 0;
        yield return FadeAlpha(darkOverlay, 1f, 0f, 1.5f);
        darkOverlay.gameObject.SetActive(false);

        yield return TypeEnding(successText);
        EndingTracker.Record("reportSuccess");

        // ...hij is er nog steeds
        yield return new WaitForSeconds(2.5f);
        if (endSting != null && endSting.clip != null)
            endSting.PlayOneShot(endSting.clip, endStingVolume);
    }

    IEnumerator WeakEnd()
    {
        progressFillImage.color = red;
        statusText.color = red;
        statusText.text = "report failed: not enough evidence (" + GameState.Evidence + "/" + chat.proofNeeded + ")";
        if (chatAudio != null) chatAudio.PlayClick();
        yield return Shake(popup, 0.4f, 12f);

        yield return new WaitForSeconds(1.2f);
        yield return FadeGroup(popupGroup, 1f, popupSeeThrough, 0.3f);
        if (chatAudio != null) chatAudio.StartTyping();
        yield return new WaitForSeconds(0.9f);
        if (chatAudio != null) chatAudio.StopTyping();
        chat.AppendToChatLog("Partner", hisLineAfterFail);
        yield return new WaitForSeconds(1.8f);

        // meteen zwart, geen fade
        SetAlpha(darkOverlay, 1f);
        popup.gameObject.SetActive(false);
        yield return new WaitForSeconds(2f);

        weakScreen.SetActive(true);
        weakText.maxVisibleCharacters = 0;
        yield return FadeAlpha(darkOverlay, 1f, 0f, 0.8f);
        darkOverlay.gameObject.SetActive(false);

        yield return TypeEnding(weakText);
        EndingTracker.Record("reportWeak");
    }

    // ---------- hulpfuncties ----------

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

    void PlayShutter()
    {
        if (evidenceCapture != null && evidenceCapture.audioSource != null && evidenceCapture.screenshotSound != null)
            evidenceCapture.audioSource.PlayOneShot(evidenceCapture.screenshotSound, evidenceCapture.screenshotVolume);
    }

    IEnumerator FlashPopup()
    {
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            popupFlash.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.8f, 0f, t / 0.25f));
            yield return null;
        }
        popupFlash.color = new Color(1f, 1f, 1f, 0f);
    }

    IEnumerator FillBar(float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            SetBar(Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetBar(to);
    }

    // de laadbalk vullen (0 = leeg, 1 = vol)
    void SetBar(float amount)
    {
        progressFill.anchorMax = new Vector2(amount, 1f);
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

    IEnumerator FadeAlpha(Image img, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            SetAlpha(img, Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetAlpha(img, to);
    }

    IEnumerator FadeGroup(CanvasGroup group, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        group.alpha = to;
    }

    IEnumerator FadeColor(Image img, Color from, Color to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            img.color = Color.Lerp(from, to, t / time);
            yield return null;
        }
        img.color = to;
    }

    void SetAlpha(Image img, float a)
    {
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}
