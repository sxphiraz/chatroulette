using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SkipSequence : MonoBehaviour
{
    [Header("The partner box that flashes colors")]
    public Image partnerFeedImage;

    [Header("Random colors to cycle through (simulating different strangers)")]
    public Sprite[] randomStrangerSprites;

    [Header("How many strangers to skip through")]
    public int skipCount = 4;

    [Header("What to call once skipping is done")]
    public ChatUIController chatUIController;

    [Header("Start screen to hide when the player clicks start")]
    public GameObject startScreen;

    [Header("Audio")]
    public ChatAudio chatAudio;

    
    List<Sprite> shownStrangers = new List<Sprite>();
    public IReadOnlyList<Sprite> ShownStrangers => shownStrangers;

    public void BeginSkips()
    {
        if (chatAudio != null)
        {
            chatAudio.PlayClick();
            chatAudio.StartAmbience();
        }

        startScreen.SetActive(false);
        StartCoroutine(RunSkips());
    }

    
    List<Sprite> BuildShuffledDeck()
    {
        List<Sprite> deck = new List<Sprite>(randomStrangerSprites);
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Sprite tmp = deck[i];
            deck[i] = deck[j];
            deck[j] = tmp;
        }
        return deck;
    }

    IEnumerator RunSkips()
    {
        Debug.Log("RunSkips started, skipCount = " + skipCount);

        if (randomStrangerSprites == null || randomStrangerSprites.Length == 0)
        {
            Debug.LogWarning("No stranger sprites assigned.");
        }
        else
        {
            shownStrangers.Clear();
            List<Sprite> deck = BuildShuffledDeck();
            int next = 0;

            for (int i = 0; i < skipCount; i++)
            {
                
                if (next >= deck.Count)
                {
                    Sprite last = deck[deck.Count - 1];
                    deck = BuildShuffledDeck();
                    if (deck.Count > 1 && deck[0] == last)
                    {
                        Sprite tmp = deck[0];
                        deck[0] = deck[deck.Count - 1];
                        deck[deck.Count - 1] = tmp;
                    }
                    next = 0;
                }

                Sprite stranger = deck[next++];
                shownStrangers.Add(stranger);
                partnerFeedImage.sprite = stranger;
                partnerFeedImage.color = Color.white;

                Debug.Log("Loop iteration " + i + " — about to wait for a key");
                yield return StartCoroutine(WaitForAnyKey());
                Debug.Log("Loop iteration " + i + " — key detected, moving on");
            }
        }

        Debug.Log("Loop finished, revealing real photo");
        partnerFeedImage.color = new Color(1f, 1f, 1f, 0f);

        yield return new WaitForSeconds(1.5f);
        chatUIController.BeginDialogue();
    }

    IEnumerator WaitForAnyKey()
    {
        yield return null;
        while (!Input.anyKeyDown)
        {
            yield return null;
        }

        yield return new WaitUntil(() => !Input.anyKey);
    }
}