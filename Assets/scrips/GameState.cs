using System.Collections.Generic;
using UnityEngine;

public static class GameState
{
    static readonly HashSet<string> flags = new HashSet<string>();
    static readonly Dictionary<string, string> values = new Dictionary<string, string>();

    public static int Suspicion { get; private set; }
    public static event System.Action<int> OnSuspicionChanged;

    public static int Evidence { get; private set; }
    public static event System.Action<int> OnEvidenceChanged;

    public static void AddEvidence()
    {
        Evidence++;
        Debug.Log("[GameState] evidence is now " + Evidence);
        OnEvidenceChanged?.Invoke(Evidence);
    }

    // the actual pictures from the screenshot button (used in the report cutscene)
    public static List<Texture2D> Shots = new List<Texture2D>();

    public static void AddShot(Texture2D shot)
    {
        Shots.Add(shot);
    }

    public static void Reset()
    {
        flags.Clear();
        values.Clear();
        Suspicion = 0;
        Evidence = 0;
        foreach (Texture2D shot in Shots)
            if (shot != null) Object.Destroy(shot);
        Shots.Clear();
        OnEvidenceChanged?.Invoke(Evidence);
        OnSuspicionChanged?.Invoke(Suspicion);
    }

    public static void SetFlag(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return;
        flags.Add(flag.Trim());
        Debug.Log("[GameState] flag set: " + flag);
    }

    // "toldRealName" = flag is set, "!toldRealName" = flag is NOT set
    public static bool Check(string condition)
    {
        if (string.IsNullOrEmpty(condition)) return true;
        condition = condition.Trim();
        if (condition[0] == '!') return !flags.Contains(condition.Substring(1).Trim());
        return flags.Contains(condition);
    }

    public static void AddSuspicion(int amount)
    {
        if (amount == 0) return;
        Suspicion = Mathf.Clamp(Suspicion + amount, 0, 10);
        Debug.Log("[GameState] suspicion is now " + Suspicion);
        OnSuspicionChanged?.Invoke(Suspicion);
    }

    public static void SetValue(string key, string value)
    {
        if (string.IsNullOrEmpty(key)) return;
        values[key.Trim()] = value;
        Debug.Log("[GameState] " + key + " = " + value);
    }

    public static string GetValue(string key, string fallback = "")
    {
        return values.TryGetValue(key, out string v) ? v : fallback;
    }

    // Replaces {name}, {age}, etc. in a line with the saved values
    public static string Fill(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
        foreach (var kv in values)
            text = text.Replace("{" + kv.Key + "}", kv.Value);

        text = text.Replace("{name}", "cutie");
        text = text.Replace("{proof}", Evidence.ToString());

        // the player's real time, like "2:14 am"
        string now = System.DateTime.Now.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture).ToLower();
        text = text.Replace("{time}", now);

        // a whole line about the time: different at night vs during the day
        int hour = System.DateTime.Now.Hour;
        bool night = hour >= 22 || hour < 5;
        string timeLine = night ? "its " + now + " and ur still up lol" : "its " + now + " for u right?";
        text = text.Replace("{timeline}", timeLine);
        return text;
    }
}