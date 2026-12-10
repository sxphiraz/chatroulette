using System.Collections;
using UnityEngine;

public class EndingManager : MonoBehaviour
{
    [Header("Close Chat Ending (desktop)")]
    public GameObject desktopEndingScreen;

    [Header("Continue Ending (stalker sequence)")]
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

    public void TriggerCloseChatEnding()
    {
        desktopEndingScreen.SetActive(true);
        EndingTracker.Record("desktop");
    }

    public void TriggerContinueEnding()
    {
        StartCoroutine(StalkerSequence());
    }

    IEnumerator StalkerSequence()
    {
        doorEndingScreen.SetActive(true);
        breathingSource.Play();
        yield return new WaitForSeconds(breathingSource.clip.length);

        knockingSource1.Play();
        yield return new WaitForSeconds(knockingSource1.clip.length + 0.3f);

        knockingSource2.Play();
        yield return new WaitForSeconds(knockingSource2.clip.length + 0.5f);

        blackOverlay.SetActive(true);

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            blackOverlayCanvasGroup.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }

        sirenSource.Play();
        yield return new WaitForSeconds(sirenSource.clip.length);

        sirenSource.Stop();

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