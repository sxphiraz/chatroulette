using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// plays the "report him" cutscene, then shows the right ending screen
// ChatUIController.onReportSuccess -> PlaySuccess
// ChatUIController.onReportWeak    -> PlayWeak
public class ReportCutscene : MonoBehaviour
{
    [Header("Other scripts")]
    public ChatUIController chat;
    public ChatAudio chatAudio;
    public EvidenceCapture evidenceCapture; // only used for its screenshot sound

    [Header("Overlay + popup")]
    public Image darkOverlay;
    public RectTransform popup;
    public CanvasGroup popupGroup;
    public Image popupFlash;

    [Header("Popup parts")]
    public RectTransform thumbRow;
    public TMP_Text proofText;
    public TMP_Text reasonText;
    public Image submitButton;
    public GameObject progressBar;
    public RectTransform progressFill;
    public Image progressFillImage;
    public TMP_Text statusText;

    [Header("Ending screens")]
    public GameObject successScreen;
    public TMP_Text successText;
    public GameObject weakScreen;
    public TMP_Text weakText;
    public Image partnerFeed;

    [Header("Words")]
    [TextArea] public string reason = "he knows where i live.\nhe wont stop messaging me.";
    public string[] hisLinesWhileSending = { "?", "what are u doing", "{name}" };
    public string hisLineAfterFail = "nice try {name}";

    [Header("Sounds")]
    public AudioSource endSting;              // quiet knock at the very end of the good ending
    [Range(0f, 1f)] public float endStingVolume = 0.35f;

    [Header("Timing")]
    public float reasonTypeSpeed = 0.05f;
    public float endingTypeSpeed = 0.06f;
    [Range(0f, 1f)] public float popupSeeThrough = 0.2f; // how see-through the popup gets while he types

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

    IEnumerator Run(bool success)
    {
        ResetPopup();

        // 1. dim the chat
        darkOverlay.gameObject.SetActive(true);
        yield return FadeAlpha(darkOverlay, 0f, 0.6f, 0.6f);

        // 2. popup pops in
        yield return PopIn();
        yield return new WaitForSeconds(0.6f);

        // 3. attach every screenshot
        yield return AttachScreenshots();
        yield return new WaitForSeconds(0.5f);

        // 4. type the reason
        yield return TypeReason();
        yield return new WaitForSeconds(0.6f);

        // 5. hit submit
        yield return PressSubmit();

        // 6. sending... and he notices
        yield return Sending(success);

        // 7. the split
        if (success)
            yield return SuccessEnd();
        else
            yield return WeakEnd();
    }

    // ---------- steps ----------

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
            k = 1f - (1f - k) * (1f - k); // ease out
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

        // make the pictures smaller if there are a lot of them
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
                raw.color = new Color(0.75f, 0.75f, 0.75f); // no picture saved, gray box

            thumb.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);

            PlayShutter();
            StartCoroutine(FlashPopup());
            proofText.text = "proof attached: " + (i + 1);

            // slap it in: big -> normal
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

        // the bar gets stuck and he starts typing in the chat behind the popup
        // (popup goes see-through so u can read him)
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

        // his camera cuts out
        yield return FadeGroup(popupGroup, 1f, popupSeeThrough, 0.3f);
        chat.AppendToChatLog("System", "stranger has disconnected.");
        yield return FadeColor(partnerFeed, partnerFeed.color, Color.black, 0.4f);

        yield return new WaitForSeconds(2f);

        // slow fade to black
        yield return FadeAlpha(darkOverlay, 0.6f, 1f, 1.2f);
        popup.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);

        // fade into the desktop and type the ending
        successScreen.SetActive(true);
        successText.maxVisibleCharacters = 0;
        yield return FadeAlpha(darkOverlay, 1f, 0f, 1.5f);
        darkOverlay.gameObject.SetActive(false);

        yield return TypeEnding(successText);
        EndingTracker.Record("reportSuccess");

        // ...he's still out there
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

        // hard cut to black, no fade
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

    // ---------- helpers ----------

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
