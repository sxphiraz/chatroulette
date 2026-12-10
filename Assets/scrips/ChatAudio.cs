using System.Collections;
using UnityEngine;

public class ChatAudio : MonoBehaviour
{
    [Header("Clips")]
    public AudioClip mouseClick;
    public AudioClip ventilatorLoop;
    public AudioClip thunderLoop;
    public AudioClip typingClip;        // your single clip with multiple clicks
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
    public float hissOverlap = 0.5f;    // eerie starts this many seconds before the hiss ends

    AudioSource sfx, ventilator, thunder, typing, hiss, eerie;
    bool creepyTriggered;

    void Awake()
    {
        sfx = MakeSource(false);
        hiss = MakeSource(false);
        typing = MakeSource(true);      // loops while she types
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

    // ---- called from other scripts ----

    public void PlayClick()
    {
        if (mouseClick != null) sfx.PlayOneShot(mouseClick, clickVolume);
    }

    // Start button: fan + thunder begin
    public void StartAmbience()
    {
        ventilator.volume = ventilatorVolume;
        thunder.volume = thunderVolume;
        if (ventilatorLoop != null) ventilator.Play();
        if (thunderLoop != null) thunder.Play();
    }

    // She starts typing a line
    public void StartTyping()
    {
        if (typingClip == null) return;
        typing.volume = typingVolume;
        typing.time = Random.Range(0f, typingClip.length * 0.5f);
        typing.Play();
    }

    // She finishes typing a line
    public void StopTyping()
    {
        typing.Stop();
    }

    // "bunny plush" line: fan + thunder out, hiss, then eerie loop
    public void TriggerCreepyPhase()
    {
        if (creepyTriggered) return;
        creepyTriggered = true;
        StartCoroutine(CreepyRoutine());
    }

    // Final choice: fade the eerie sound out
    public void StopEerie()
    {
        StartCoroutine(FadeOutAndStop(eerie, fadeOutTime));
    }

    // ---- internals ----

    IEnumerator CreepyRoutine()
    {
        StartCoroutine(FadeOutAndStop(ventilator, fadeOutTime));
        StartCoroutine(FadeOutAndStop(thunder, fadeOutTime));

        if (radioHiss != null)
        {
            hiss.volume = hissVolume;
            hiss.Play();
        }

        float wait = (radioHiss != null) ? Mathf.Max(0f, radioHiss.length - hissOverlap) : 0f;
        yield return new WaitForSeconds(wait);

        if (eerieLoop == null) yield break;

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