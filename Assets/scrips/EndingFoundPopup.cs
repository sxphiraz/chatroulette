using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// the little box that slides in at the corner when u reach an ending
// keep this object ACTIVE (it hides itself with the CanvasGroup)
public class EndingFoundPopup : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform box;
    public TMP_Text titleText;   // "NEW ENDING" / "ending"
    public TMP_Text nameText;    // the ending's name
    public TMP_Text countText;   // "endings found 3/4"
    public TMP_Text hintText;    // a hint for an ending u haven't found

    public Button restartButton; // "play again"

    public float delay = 1f;
    public AudioSource sound;    // optional

    Vector2 shownPos;

    void Awake()
    {
        shownPos = box.anchoredPosition;
        Hide();

        if (restartButton != null)
            restartButton.onClick.AddListener(Restart);
    }

    void Hide()
    {
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    // start the whole game over (reloads the scene, so everything goes back to normal)
    void Restart()
    {
        GameState.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnEnable()
    {
        EndingTracker.OnEndingFound += Show;
    }

    void OnDisable()
    {
        EndingTracker.OnEndingFound -= Show;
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

        // slide up + fade in
        Vector2 startPos = shownPos + new Vector2(0f, -40f);
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.5f);
            k = 1f - (1f - k) * (1f - k); // ease out
            box.anchoredPosition = Vector2.Lerp(startPos, shownPos, k);
            group.alpha = k;
            yield return null;
        }
        box.anchoredPosition = shownPos;
        group.alpha = 1f;

        // now the play again button can be clicked
        group.interactable = true;
        group.blocksRaycasts = true;
    }
}
