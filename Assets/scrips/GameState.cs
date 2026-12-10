using System.Collections.Generic;
using UnityEngine;

// Alles wat het spel tijdens één potje onthoudt:
// flags (keuzes), opgeslagen waardes (zoals haar naam), de meter en het bewijs.
// "static" betekent: er is er maar één van, en elk script kan erbij.
public static class GameState
{
    static readonly HashSet<string> flags = new HashSet<string>();
    static readonly Dictionary<string, string> values = new Dictionary<string, string>();

    // de Connection Meter (0 t/m 10): gaat omhoog als zij te veel deelt
    public static int Suspicion { get; private set; }
    public static event System.Action<int> OnSuspicionChanged;

    // hoeveel screenshots (bewijs) zij heeft gemaakt
    public static int Evidence { get; private set; }
    public static event System.Action<int> OnEvidenceChanged;

    // de echte plaatjes van de screenshotknop (gebruikt in de rapporteer-cutscene en op het bureaublad)
    public static List<Texture2D> Shots = new List<Texture2D>();

    public static void AddEvidence()
    {
        Evidence++;
        Debug.Log("[GameState] bewijs is nu " + Evidence);
        OnEvidenceChanged?.Invoke(Evidence);
    }

    public static void AddShot(Texture2D shot)
    {
        Shots.Add(shot);
    }

    // alles weer op nul voor een nieuw potje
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
        Debug.Log("[GameState] flag gezet: " + flag);
    }

    // "ToldName" = de flag is gezet, "!ToldName" = de flag is NIET gezet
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
        Debug.Log("[GameState] meter is nu " + Suspicion);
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

    // Vervangt {name}, {proof}, {time} enz. in een zin door de echte waardes
    public static string Fill(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;

        // eerst alles wat is opgeslagen (zoals {name} als zij haar naam heeft gegeven)
        foreach (var kv in values)
            text = text.Replace("{" + kv.Key + "}", kv.Value);

        // geen naam gegeven? dan noemt hij haar "cutie"
        text = text.Replace("{name}", "cutie");
        text = text.Replace("{proof}", Evidence.ToString());

        // de echte tijd van de speler, zoals "2:14 am"
        string now = System.DateTime.Now.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture).ToLower();
        text = text.Replace("{time}", now);

        // een hele zin over de tijd: 's nachts anders dan overdag
        int hour = System.DateTime.Now.Hour;
        bool night = hour >= 22 || hour < 5;
        string timeLine = night ? "its " + now + " and ur still up lol" : "its " + now + " for u right?";
        text = text.Replace("{timeline}", timeLine);

        return text;
    }
}
