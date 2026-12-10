using System.Collections;
using UnityEngine;
using TMPro;

// Laat haar gedachtes zien als een ondertitel onderin haar webcam.
// Wordt gebruikt door de klikbare dingen in haar kamer (RoomHotspot).
public class RoomThoughts : MonoBehaviour
{
    public CanvasGroup bar;          // de donkere balk onderin haar webcam
    public TMP_Text thoughtText;
    public float showTime = 3.5f;

    [Header("Hint als de chat begint")]
    public ChatUIController chat;
    public string hint = "(click stuff in ur room)";

    bool hintShown = false;

    void Awake()
    {
        bar.alpha = 0f;
    }

    void OnEnable()
    {
        if (chat != null) chat.OnNodeStarted += FirstNode;
    }

    void OnDisable()
    {
        if (chat != null) chat.OnNodeStarted -= FirstNode;
    }

    // de hint één keer laten zien, als hij voor het eerst iets zegt
    void FirstNode(DialogueNode node)
    {
        if (hintShown) return;
        hintShown = true;
        Show(hint);
    }

    // wordt aangeroepen door een RoomHotspot als je erop klikt
    public void Notice(RoomHotspot spot)
    {
        Show(spot.thought);

        // de eerste keer dat je iets opmerkt, word je wat voorzichtiger (meter omlaag)
        if (!spot.noticed)
        {
            spot.noticed = true;
            GameState.AddSuspicion(spot.suspicionChange);
            if (!string.IsNullOrEmpty(spot.setFlag)) GameState.SetFlag(spot.setFlag);
        }
    }

    public void Show(string text)
    {
        StopAllCoroutines();
        StartCoroutine(ShowRoutine(GameState.Fill(text)));
    }

    IEnumerator ShowRoutine(string text)
    {
        thoughtText.text = text;

        // invagen
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            bar.alpha = Mathf.Max(bar.alpha, t / 0.2f);
            yield return null;
        }
        bar.alpha = 1f;

        yield return new WaitForSeconds(showTime);

        // uitvagen
        t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            bar.alpha = 1f - t / 0.5f;
            yield return null;
        }
        bar.alpha = 0f;
    }
}
