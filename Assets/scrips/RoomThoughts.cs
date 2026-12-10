using System.Collections;
using UnityEngine;
using TMPro;

// shows her thoughts as a little subtitle bar at the bottom of her webcam
public class RoomThoughts : MonoBehaviour
{
    public CanvasGroup bar;          // the dark strip at the bottom of her cam
    public TMP_Text thoughtText;
    public float showTime = 3.5f;

    [Header("Hint when the chat starts")]
    public ChatUIController chat;
    public string hint = "(click stuff in ur room)";

    int noticed = 0;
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

    // show the hint once, when he first says something
    void FirstNode(DialogueNode node)
    {
        if (hintShown) return;
        hintShown = true;
        Show(hint);
    }

    // called by a RoomHotspot when u click it
    public void Notice(RoomHotspot spot)
    {
        Show(spot.thought);

        // the first time u notice something, u get a bit more careful
        if (!spot.noticed)
        {
            spot.noticed = true;
            noticed++;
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

        // fade in
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            bar.alpha = Mathf.Max(bar.alpha, t / 0.2f);
            yield return null;
        }
        bar.alpha = 1f;

        yield return new WaitForSeconds(showTime);

        // fade out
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
