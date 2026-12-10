using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Het vakje rechtsonder dat in beeld schuift als je een einde haalt,
// plus de grote "play again"-knop in het midden.
// Laat dit object AAN staan: het verbergt zichzelf met de CanvasGroup.
public class EndingFoundPopup : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform box;
    public TMP_Text titleText;   // "NEW ENDING" of "ending"
    public TMP_Text nameText;    // de naam van het einde
    public TMP_Text countText;   // "endings found 3/7"
    public TMP_Text hintText;    // een hint voor een einde dat je nog niet hebt

    public Button restartButton; // "play again"

    public float delay = 1f;     // zoveel seconden na het einde komt het vakje
    public AudioSource sound;    // optioneel

    Vector2 shownPos;

    void Awake()
    {
        shownPos = box.anchoredPosition;
        Hide();

        if (restartButton != null)
            restartButton.onClick.AddListener(Restart);
    }

    void OnEnable()
    {
        EndingTracker.OnEndingFound += Show;
    }

    void OnDisable()
    {
        EndingTracker.OnEndingFound -= Show;
    }

    void Hide()
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    // het hele spel opnieuw (de scene wordt opnieuw geladen, dus alles staat weer op begin)
    void Restart()
    {
        GameState.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Show(string id, bool isNew)
    {
        StopAllCoroutines();
        StartCoroutine(ShowRoutine(id, isNew));
    }

    IEnumerator ShowRoutine(string id, bool isNew)
    {
        yield return new WaitForSeconds(delay);

        titleText.text = isNew ? "NEW ENDING" : "ending";
        nameText.text = EndingTracker.NameOf(id);
        countText.text = "endings found " + EndingTracker.FoundCount + "/" + EndingTracker.Total;
        if (hintText != null) hintText.text = EndingTracker.GetHint();

        if (sound != null) sound.Play();

        // omhoog schuiven en invagen
        Vector2 startPos = shownPos + new Vector2(0f, -40f);
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.5f);
            k = 1f - (1f - k) * (1f - k);   // eerst snel, dan langzaam (ease out)
            box.anchoredPosition = Vector2.Lerp(startPos, shownPos, k);
            group.alpha = k;
            yield return null;
        }
        box.anchoredPosition = shownPos;
        group.alpha = 1f;

        // nu kan er op "play again" geklikt worden
        group.interactable = true;
        group.blocksRaycasts = true;
    }
}
