using System.Collections;
using UnityEngine;

// De twee oorspronkelijke eindes:
// - "that was weird": je sluit de chat en ziet je bureaublad
// - "knock knock": hij staat voor je deur (ademhaling, kloppen, sirenes, arrestatiebevel)
public class EndingManager : MonoBehaviour
{
    [Header("Einde: chat sluiten (bureaublad)")]
    public GameObject desktopEndingScreen;

    [Header("Einde: stalker (deur)")]
    public GameObject doorEndingScreen;
    public AudioSource breathingSource;
    public AudioSource knockingSource1;
    public AudioSource knockingSource2;

    public GameObject blackOverlay;
    public CanvasGroup blackOverlayCanvasGroup;
    public float fadeDuration = 2f;

    public AudioSource sirenSource;

    public GameObject arrestPaperScreen;
    public CanvasGroup arrestPaperCanvasGroup;
    public float paperFadeDuration = 1.5f;
    public AudioSource paperRustleSource;

    bool endingStarted = false;     // zodat een einde maar één keer kan starten

    public void TriggerCloseChatEnding()
    {
        if (endingStarted) return;
        endingStarted = true;

        desktopEndingScreen.SetActive(true);
        EndingTracker.Record("desktop");
    }

    public void TriggerContinueEnding()
    {
        if (endingStarted) return;
        endingStarted = true;

        StartCoroutine(StalkerSequence());
    }

    IEnumerator StalkerSequence()
    {
        // 1. de deur, en iemand ademt erachter
        doorEndingScreen.SetActive(true);
        breathingSource.Play();
        yield return new WaitForSeconds(breathingSource.clip.length);

        // 2. kloppen... en nog een keer
        knockingSource1.Play();
        yield return new WaitForSeconds(knockingSource1.clip.length + 0.3f);

        knockingSource2.Play();
        yield return new WaitForSeconds(knockingSource2.clip.length + 0.5f);

        // 3. langzaam naar zwart
        blackOverlay.SetActive(true);

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            blackOverlayCanvasGroup.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }

        // 4. sirenes
        sirenSource.Play();
        yield return new WaitForSeconds(sirenSource.clip.length);
        sirenSource.Stop();

        // 5. het arrestatiebevel verschijnt
        arrestPaperCanvasGroup.alpha = 0f;
        arrestPaperScreen.SetActive(true);

        paperRustleSource.Play();

        float p = 0f;
        while (p < paperFadeDuration)
        {
            p += Time.deltaTime;
            arrestPaperCanvasGroup.alpha = Mathf.Clamp01(p / paperFadeDuration);
            yield return null;
        }

        EndingTracker.Record("stalker");
    }
}
