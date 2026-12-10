using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// De "Connection Meter" onderin het scherm.
// Hoe meer zij deelt (GameState.Suspicion), hoe voller en roder de balk wordt.
public class ConnectionMeter : MonoBehaviour
{
    [Header("De gekleurde vulling (BarFill). Geen sprite nodig")]
    public Image barFillImage;

    [Header("Instellingen van de balk")]
    public int segments = 9;
    public int minValue = 0;
    public int maxValue = 10;
    public float stepDelay = 0.12f;     // tijd tussen elk vakje dat erbij komt

    [Header("Ruimte tussen de vulling en de rand (pixels)")]
    public float padLeft = 6f;
    public float padRight = 6f;
    public float padVertical = 6f;

    [Header("Kleuren")]
    public Color calmColor = new Color(0.435f, 0.561f, 0.690f);   // blauwgrijs
    public Color dangerColor = new Color(0.78f, 0.15f, 0.15f);    // rood

    RectTransform fillRect;
    float origLeft, origWidth, origCenterY, origHeight;
    bool setupDone;

    int shownSegments;      // hoeveel vakjes er nu te zien zijn
    int targetSegments;     // hoeveel vakjes het moeten worden
    Coroutine stepRoutine;

    void OnEnable()
    {
        GameState.OnSuspicionChanged += OnChanged;
    }

    void OnDisable()
    {
        GameState.OnSuspicionChanged -= OnChanged;
    }

    void Start()
    {
        Setup();
        shownSegments = SegmentsFor(GameState.Suspicion);
        targetSegments = shownSegments;
        Apply();
    }

    // onthoudt de originele maat van de balk en zet het draaipunt links,
    // zodat de balk vanaf links groeit
    void Setup()
    {
        if (setupDone || barFillImage == null) return;

        fillRect = barFillImage.rectTransform;

        float w = fillRect.rect.width;
        float h = fillRect.rect.height;
        origLeft = fillRect.anchoredPosition.x - fillRect.pivot.x * w;
        origCenterY = fillRect.anchoredPosition.y + (0.5f - fillRect.pivot.y) * h;
        origWidth = w;
        origHeight = h;

        fillRect.anchorMin = new Vector2(0.5f, 0.5f);
        fillRect.anchorMax = new Vector2(0.5f, 0.5f);
        fillRect.pivot = new Vector2(0f, 0.5f);

        setupDone = true;
    }

    // rekent een waarde (0 t/m 10) om naar een aantal vakjes
    int SegmentsFor(int value)
    {
        float t = Mathf.InverseLerp(minValue, maxValue, value);
        return Mathf.Clamp(Mathf.RoundToInt(t * segments), 0, segments);
    }

    void OnChanged(int value)
    {
        targetSegments = SegmentsFor(value);
        if (stepRoutine == null) stepRoutine = StartCoroutine(StepToTarget());
    }

    // één vakje tegelijk erbij of eraf, zodat je het ziet bewegen
    IEnumerator StepToTarget()
    {
        while (shownSegments != targetSegments)
        {
            shownSegments += (targetSegments > shownSegments) ? 1 : -1;
            Apply();
            yield return new WaitForSeconds(stepDelay);
        }
        stepRoutine = null;
    }

    // zet de breedte en kleur van de balk
    void Apply()
    {
        Setup();
        if (barFillImage == null) return;

        float t = (float)shownSegments / segments;
        float usableWidth = origWidth - padLeft - padRight;

        fillRect.anchoredPosition = new Vector2(origLeft + padLeft, origCenterY);
        fillRect.sizeDelta = new Vector2(usableWidth * t, origHeight - 2f * padVertical);
        barFillImage.color = Color.Lerp(calmColor, dangerColor, t);
    }
}
