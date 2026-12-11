using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class EndingFoundPopup : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform box;
    public TMP_Text titleText;
    public TMP_Text nameText;
    public TMP_Text countText;
    public TMP_Text hintText;

    public Button restartButton;

    public float delay = 1f;
    public AudioSource sound;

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

        Vector2 startPos = shownPos + new Vector2(0f, -40f);
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.5f);
            k = 1f - (1f - k) * (1f - k);
            box.anchoredPosition = Vector2.Lerp(startPos, shownPos, k);
            group.alpha = k;
            yield return null;
        }
        box.anchoredPosition = shownPos;
        group.alpha = 1f;

        group.interactable = true;
        group.blocksRaycasts = true;
    }
}
