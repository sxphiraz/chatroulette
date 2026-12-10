using System.Collections.Generic;
using UnityEngine;

// Onthoudt welke eindes de speler heeft gevonden.
// Dit wordt opgeslagen met PlayerPrefs, dus het blijft bewaard als je het spel afsluit.
public static class EndingTracker
{
    // alle eindes van het spel. Voeg je een einde toe? Zet dan het id, de naam en de hint
    // op DEZELFDE plek in alle drie de lijsten.
    public static readonly string[] AllIds   = { "desktop",        "stalker",     "reportSuccess", "reportWeak",       "tellSafe",         "tellTooLate", "skipEarly" };
    public static readonly string[] AllNames = { "that was weird", "knock knock", "banned",        "not enough proof", "someone listened", "too late",    "u cant skip me" };

    // een vage hint per einde, die je ziet nadat je een ánder einde hebt gevonden
    public static readonly string[] AllHints =
    {
        "hint: sometimes the best move is just leaving",
        "hint: what if u ask him to leave u alone?",
        "hint: screenshots matter. collect enough proof",
        "hint: what if u report him with barely any proof?",
        "hint: u dont have to deal w this alone",
        "hint: telling someone works better if u didnt overshare",
        "hint: what if u never let him get weird?",
    };

    // het bonus-einde (praten met de vreemden). Telt niet mee in de X/7.
    public const string BonusId = "not alone";

    // laat het eindes-schermpje weten: "er is net een einde gevonden" (id, is het nieuw?)
    public static event System.Action<string, bool> OnEndingFound;

    public static int Total
    {
        get { return AllIds.Length; }
    }

    // heeft de speler dit einde al eens gehaald?
    public static bool Has(string id)
    {
        return PlayerPrefs.GetInt("ending_" + id, 0) == 1;
    }

    public static int FoundCount
    {
        get
        {
            int count = 0;
            foreach (string id in AllIds)
                if (Has(id)) count++;
            return count;
        }
    }

    public static string NameOf(string id)
    {
        for (int i = 0; i < AllIds.Length; i++)
            if (AllIds[i] == id) return AllNames[i];
        return id;
    }

    // een hint voor een willekeurig einde dat je nog niet hebt
    public static string GetHint()
    {
        List<string> hints = new List<string>();
        for (int i = 0; i < AllIds.Length; i++)
            if (!Has(AllIds[i]) && i < AllHints.Length) hints.Add(AllHints[i]);

        if (hints.Count == 0) return "u found every ending.";
        return hints[Random.Range(0, hints.Count)];
    }

    // zet flags zodat zijn zinnen kunnen reageren op je vorige potje:
    // "ReturningPlayer" als je al eens een einde hebt gehaald, en "Last_<id>" voor hoe het laatste eindigde
    public static void ApplyMemoryFlags()
    {
        string last = PlayerPrefs.GetString("lastEnding", "");
        if (last == "") return;

        GameState.SetFlag("ReturningPlayer");
        GameState.SetFlag("Last_" + last);
        GameState.SetValue("runs", PlayerPrefs.GetInt("endingsReached", 0).ToString());
    }

    // roep dit aan als een einde gehaald is
    public static void Record(string id)
    {
        bool isNew = !Has(id);
        if (isNew)
            PlayerPrefs.SetInt("ending_" + id, 1);

        // hij onthoudt hoe je laatste potje eindigde
        PlayerPrefs.SetString("lastEnding", id);
        PlayerPrefs.SetInt("endingsReached", PlayerPrefs.GetInt("endingsReached", 0) + 1);
        PlayerPrefs.Save();

        Debug.Log("[EndingTracker] " + id + (isNew ? " (NIEUW)" : "") + " - gevonden " + FoundCount + "/" + Total);
        if (OnEndingFound != null) OnEndingFound(id, isNew);
    }

    // wist alle voortgang (handig bij het testen)
    public static void ResetAll()
    {
        foreach (string id in AllIds)
            PlayerPrefs.DeleteKey("ending_" + id);
        PlayerPrefs.DeleteKey("ending_" + BonusId);
        PlayerPrefs.DeleteKey("lastEnding");
        PlayerPrefs.DeleteKey("endingsReached");
        PlayerPrefs.Save();
        Debug.Log("[EndingTracker] alle eindes gewist");
    }
}
