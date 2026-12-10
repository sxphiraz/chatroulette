using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvidenceCapture : MonoBehaviour
{
    [Header("UI")]
    public Button screenshotButton;
    public TMP_Text proofCounterText;
    public Image flashImage;

    [Header("Settings")]
    public float flashTime = 0.25f;

    [Header("Audio (optional)")]
    public AudioSource audioSource;
    public AudioClip screenshotSound;
    [Range(0f, 1f)] public float screenshotVolume = 0.8f;

    float windowEndsAt;

    public bool WindowOpen
    {
        get { return Time.time < windowEndsAt && !capturedThisWindow; }
    }
    bool capturedThisWindow = true;

    void OnEnable()
    {
        GameState.OnEvidenceChanged += UpdateCounter;
    }

    void OnDisable()
    {
        GameState.OnEvidenceChanged -= UpdateCounter;
    }

    void Start()
    {
        if (screenshotButton != null)
            screenshotButton.onClick.AddListener(OnScreenshotClicked);

        if (flashImage != null)
            flashImage.color = new Color(1f, 1f, 1f, 0f);

        UpdateCounter(GameState.Evidence);

        if (screenshotButton != null)
            screenshotButton.gameObject.SetActive(false);
    }

    // called by ChatUIController when a creepy node starts
    public void OpenWindow(float seconds)
    {
        windowEndsAt = Time.time + seconds;
        capturedThisWindow = false;

        if (screenshotButton != null)
            screenshotButton.gameObject.SetActive(true);
    }

    void Update()
    {
        if (screenshotButton != null && screenshotButton.gameObject.activeSelf && Time.time >= windowEndsAt)
            screenshotButton.gameObject.SetActive(false);
    }

    void OnScreenshotClicked()
    {
        bool counts = Time.time < windowEndsAt && !capturedThisWindow;

        StopAllCoroutines();

        if (counts)
        {
            capturedThisWindow = true;
           GameState.AddEvidence();
            screenshotButton.gameObject.SetActive(false);
            StartCoroutine(TakePictureThenFlash());
        }
        else
        {
            StartCoroutine(Flash());
        }

       if (audioSource != null && screenshotSound != null)
            audioSource.PlayOneShot(screenshotSound, screenshotVolume);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    // grab the real screen first (so the white flash isn't in the picture), then flash
    IEnumerator TakePictureThenFlash()
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        GameState.AddShot(shot);
        yield return Flash();
    }

    void UpdateCounter(int count)
    {
        if (proofCounterText != null)
            proofCounterText.text = "proof: " + count;
    }

    IEnumerator Flash()
    {
        if (flashImage == null) yield break;

        float t = 0f;
        while (t < flashTime)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(0.8f, 0f, t / flashTime);
            flashImage.color = new Color(1f, 1f, 1f, a);
            yield return null;
        }
        flashImage.color = new Color(1f, 1f, 1f, 0f);
    }
}
