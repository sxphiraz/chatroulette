using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Het begin van het spel: je skipt een paar vreemden (elke toets = volgende),
// daarna kom je bij hem uit en begint het gesprek.
public class SkipSequence : MonoBehaviour
{
    [Header("Het webcamvak van de ander")]
    public Image partnerFeedImage;

    [Header("Foto's van de vreemden die voorbijkomen")]
    public Sprite[] randomStrangerSprites;

    [Header("Hoeveel vreemden je skipt")]
    public int skipCount = 4;

    [Header("Wat er daarna start")]
    public ChatUIController chatUIController;

    [Header("Startscherm dat verdwijnt als je op start drukt")]
    public GameObject startScreen;

    [Header("Geluid")]
    public ChatAudio chatAudio;

    // welke vreemden er deze keer voorbij zijn gekomen
    List<Sprite> shownStrangers = new List<Sprite>();
    public IReadOnlyList<Sprite> ShownStrangers => shownStrangers;

    // de startknop roept dit aan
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

    // de foto's in een willekeurige volgorde zetten (zoals kaarten schudden)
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
        Debug.Log("Skippen begint, aantal = " + skipCount);

        if (randomStrangerSprites == null || randomStrangerSprites.Length == 0)
        {
            Debug.LogWarning("Er zijn geen foto's van vreemden ingesteld.");
        }
        else
        {
            shownStrangers.Clear();
            List<Sprite> deck = BuildShuffledDeck();
            int next = 0;

            for (int i = 0; i < skipCount; i++)
            {
                // stapel op? opnieuw schudden, maar niet twee keer dezelfde achter elkaar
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

                // wachten tot de speler een toets indrukt
                yield return StartCoroutine(WaitForAnyKey());
            }
        }

        // klaar met skippen: zijn echte foto (staat in de achtergrond) wordt zichtbaar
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
