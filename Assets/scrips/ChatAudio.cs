using System.Collections;
using UnityEngine;

// Regelt alle achtergrondgeluiden van de chat:
// muisklik, ventilator, onweer, typen, radioruis en de enge loop.
public class ChatAudio : MonoBehaviour
{
    [Header("Geluiden")]
    public AudioClip mouseClick;
    public AudioClip ventilatorLoop;
    public AudioClip thunderLoop;
    public AudioClip typingClip;        // één clip met meerdere toetsaanslagen
    public AudioClip radioHiss;
    public AudioClip eerieLoop;

    [Header("Volumes")]
    [Range(0f, 1f)] public float clickVolume = 0.8f;
    [Range(0f, 1f)] public float ventilatorVolume = 0.3f;
    [Range(0f, 1f)] public float thunderVolume = 0.4f;
    [Range(0f, 1f)] public float typingVolume = 0.5f;
    [Range(0f, 1f)] public float hissVolume = 0.6f;
    [Range(0f, 1f)] public float eerieVolume = 0.5f;

    [Header("Timing")]
    public float fadeOutTime = 1f;
    public float eerieFadeInTime = 2f;
    public float hissOverlap = 0.5f;    // de enge loop begint zoveel seconden voordat de ruis stopt

    AudioSource sfx, ventilator, thunder, typing, hiss, eerie;
    bool creepyTriggered;

    void Awake()
    {
        // voor elk soort geluid een eigen AudioSource, zodat ze tegelijk kunnen spelen
        sfx = MakeSource(false);
        hiss = MakeSource(false);
        typing = MakeSource(true);      // herhaalt zolang zij typt
        ventilator = MakeSource(true);
        thunder = MakeSource(true);
        eerie = MakeSource(true);

        typing.clip = typingClip;
        ventilator.clip = ventilatorLoop;
        thunder.clip = thunderLoop;
        eerie.clip = eerieLoop;
        hiss.clip = radioHiss;
    }

    AudioSource MakeSource(bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        return s;
    }

    // ---------- deze functies worden door andere scripts aangeroepen ----------

    public void PlayClick()
    {
        if (mouseClick != null) sfx.PlayOneShot(mouseClick, clickVolume);
    }

    // startknop: ventilator en onweer beginnen
    public void StartAmbience()
    {
        ventilator.volume = ventilatorVolume;
        thunder.volume = thunderVolume;
        if (ventilatorLoop != null) ventilator.Play();
        if (thunderLoop != null) thunder.Play();
    }

    // zij begint een bericht te typen
    public void StartTyping()
    {
        if (typingClip == null) return;
        typing.volume = typingVolume;
        typing.time = Random.Range(0f, typingClip.length * 0.5f);   // elke keer op een ander stukje beginnen
        typing.Play();
    }

    // zij is klaar met typen
    public void StopTyping()
    {
        typing.Stop();
    }

    // de "bunny plush"-zin: ventilator en onweer weg, ruis, daarna de enge loop
    public void TriggerCreepyPhase()
    {
        if (creepyTriggered) return;
        creepyTriggered = true;
        StartCoroutine(CreepyRoutine());
    }

    // aan het einde: de enge loop langzaam laten wegvallen
    public void StopEerie()
    {
        StartCoroutine(FadeOutAndStop(eerie, fadeOutTime));
    }

    // ---------- intern ----------

    IEnumerator CreepyRoutine()
    {
        StartCoroutine(FadeOutAndStop(ventilator, fadeOutTime));
        StartCoroutine(FadeOutAndStop(thunder, fadeOutTime));

        if (radioHiss != null)
        {
            hiss.volume = hissVolume;
            hiss.Play();
        }

        // wachten tot de ruis bijna klaar is
        float wait = (radioHiss != null) ? Mathf.Max(0f, radioHiss.length - hissOverlap) : 0f;
        yield return new WaitForSeconds(wait);

        if (eerieLoop == null) yield break;

        // de enge loop rustig harder laten worden
        eerie.volume = 0f;
        eerie.Play();
        float t = 0f;
        while (t < eerieFadeInTime)
        {
            t += Time.deltaTime;
            eerie.volume = Mathf.Lerp(0f, eerieVolume, t / eerieFadeInTime);
            yield return null;
        }
        eerie.volume = eerieVolume;
    }

    IEnumerator FadeOutAndStop(AudioSource src, float duration)
    {
        float start = src.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            src.volume = Mathf.Lerp(start, 0f, t / duration);
            yield return null;
        }
        src.Stop();
    }
}
