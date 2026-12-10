using UnityEngine;

// remembers which endings the player has found (saved with PlayerPrefs, so it stays after closing the game)
public static class EndingTracker
{
    // every ending in the game. when u add a new ending, add its id AND its name here (same spot in both lists)
    public static readonly string[] AllIds   = { "desktop",        "stalker",     "reportSuccess", "reportWeak",       "tellSafe",        "tellTooLate", "skipEarly" };
    public static readonly string[] AllNames = { "that was weird", "knock knock", "banned",        "not enough proof", "someone listened", "too late",    "u cant skip me" };

    // a vague hint for each ending (same order as above), shown after u find a different one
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

    // a hint for a random ending u haven't found yet
    public static string GetHint()
    {
        System.Collections.Generic.List<string> hints = new System.Collections.Generic.List<string>();
        for (int i = 0; i < AllIds.Length; i++)
            if (!Has(AllIds[i]) && i < AllHints.Length) hints.Add(AllHints[i]);

        if (hints.Count == 0) return "u found every ending.";
        return hints[Random.Range(0, hints.Count)];
    }

    // tells the popup "an ending was just found" (id, is it new?)
    public static event System.Action<string, bool> OnEndingFound;

    public static int Total
    {
        get { return AllIds.Length; }
    }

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

    // sets flags so his lines can react to ur past runs:
    // "ReturningPlayer" if u finished at least one run, and "Last_<id>" for how the last one ended
    public static void ApplyMemoryFlags()
    {
        string last = PlayerPrefs.GetString("lastEnding", "");
        if (last == "") return;

        GameState.SetFlag("ReturningPlayer");
        GameState.SetFlag("Last_" + last);
        GameState.SetValue("runs", PlayerPrefs.GetInt("endingsReached", 0).ToString());
    }

    // call this when an ending is reached
    public static void Record(string id)
    {
        bool isNew = !Has(id);
        if (isNew)
            PlayerPrefs.SetInt("ending_" + id, 1);

        // he remembers how ur last run ended
        PlayerPrefs.SetString("lastEnding", id);
        PlayerPrefs.SetInt("endingsReached", PlayerPrefs.GetInt("endingsReached", 0) + 1);
        PlayerPrefs.Save();

        Debug.Log("[EndingTracker] " + id + (isNew ? " (NEW)" : "") + " - found " + FoundCount + "/" + Total);
        if (OnEndingFound != null) OnEndingFound(id, isNew);
    }

    // wipes all progress (for testing)
    public static void ResetAll()
    {
        foreach (string id in AllIds)
            PlayerPrefs.DeleteKey("ending_" + id);
        PlayerPrefs.DeleteKey("ending_not alone");
        PlayerPrefs.DeleteKey("lastEnding");
        PlayerPrefs.DeleteKey("endingsReached");
        PlayerPrefs.Save();
        Debug.Log("[EndingTracker] all endings reset");
    }
}
