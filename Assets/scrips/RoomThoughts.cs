using System.Collections;
using UnityEngine;
using TMPro;

public class RoomThoughts : MonoBehaviour
{
    public CanvasGroup bar;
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

    void FirstNode(DialogueNode node)
    {
        if (hintShown) return;
        hintShown = true;
        Show(hint);
    }

    public void Notice(RoomHotspot spot)
    {
        Show(spot.thought);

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

        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            bar.alpha = Mathf.Max(bar.alpha, t / 0.2f);
            yield return null;
        }
        bar.alpha = 1f;

        yield return new WaitForSeconds(showTime);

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
