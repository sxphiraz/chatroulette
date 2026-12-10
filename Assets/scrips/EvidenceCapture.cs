using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// De screenshotknop. Bij een enge zin gaat hij even aan (een "venster" van een paar seconden).
// Druk je op tijd, dan telt het als bewijs en wordt er een echte foto van het scherm gemaakt.
public class EvidenceCapture : MonoBehaviour
{
    [Header("UI")]
    public Button screenshotButton;
    public TMP_Text proofCounterText;
    public Image flashImage;

    [Header("Instellingen")]
    public float flashTime = 0.25f;

    [Header("Geluid (optioneel)")]
    public AudioSource audioSource;
    public AudioClip screenshotSound;
    [Range(0f, 1f)] public float screenshotVolume = 0.8f;

    float windowEndsAt;                 // tot wanneer de knop aan staat
    bool capturedThisWindow = true;     // is er in dit venster al een screenshot gemaakt?

    // staat het screenshot-venster nu open?
    public bool WindowOpen
    {
        get { return Time.time < windowEndsAt && !capturedThisWindow; }
    }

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

    // wordt door ChatUIController aangeroepen bij een enge zin
    public void OpenWindow(float seconds)
    {
        windowEndsAt = Time.time + seconds;
        capturedThisWindow = false;

        if (screenshotButton != null)
            screenshotButton.gameObject.SetActive(true);
    }

    void Update()
    {
        // tijd voorbij? knop weer weg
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

    // eerst het echte scherm vastleggen (zonder de witte flits), daarna pas flitsen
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

    // korte witte flits, zoals een camera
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
