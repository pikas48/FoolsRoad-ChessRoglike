using System.Collections;
using UnityEngine;

public class MainMenuMusicCrossfader : MonoBehaviour
{
    [Header("Clips")]
    public AudioClip first;
    public AudioClip second;
    public AudioClip third;

    [Header("Timing")]
    [Min(0f)] public float initialDelay = 3f;

    [Tooltip("Extra silence time after a track finishes (before the next starts). Set 0 for continuous music.")]
    [Min(0f)] public float gapBetweenTracks = 0f;

    [Tooltip("How long the overlap/fade lasts.")]
    [Min(0.05f)] public float crossfadeDuration = 2f;

    [Header("Volume (uses GameMenuOverlay pref)")]
    public string musicVolumePrefKey = "opt_music_vol";
    [Range(0f, 1f)] public float baseVolume = 1f;

    [Header("Stop Fade")]
    [Min(0f)] public float fadeOutDuration = 1.0f;

    [Header("Audio Sources (2D, not looping)")]
    public AudioSource sourceA;
    public AudioSource sourceB;

    Coroutine _routine;
    Coroutine _stopFadeRoutine;

    // Multipliers for each source (0..1) controlled by crossfades
    float _aMul = 0f;
    float _bMul = 0f;

    // Global fade (0..1) used for FadeOutAndStop
    float _globalMul = 1f;

    bool _stopping;

    void Reset()
    {
        // Auto-create 2 sources if you add this script fresh
        sourceA = GetComponent<AudioSource>();
        if (sourceA == null) sourceA = gameObject.AddComponent<AudioSource>();
        sourceB = gameObject.AddComponent<AudioSource>();

        SetupSource(sourceA);
        SetupSource(sourceB);
    }

    void Awake()
    {
        if (sourceA == null || sourceB == null)
        {
            // Fallback: try to find two AudioSources on this GO
            var sources = GetComponents<AudioSource>();
            if (sources.Length >= 2) { sourceA = sources[0]; sourceB = sources[1]; }
            else
            {
                if (sources.Length == 1) sourceA = sources[0];
                if (sourceA == null) sourceA = gameObject.AddComponent<AudioSource>();
                sourceB = gameObject.AddComponent<AudioSource>();
            }
        }

        SetupSource(sourceA);
        SetupSource(sourceB);
    }

    void OnEnable() => Begin();
    void OnDisable() => StopImmediate();

    void Update()
    {
        float user = Mathf.Clamp01(PlayerPrefs.GetFloat(musicVolumePrefKey, 1f));
        float v = user * baseVolume * _globalMul;

        if (sourceA) sourceA.volume = v * _aMul;
        if (sourceB) sourceB.volume = v * _bMul;
    }

    void SetupSource(AudioSource s)
    {
        if (!s) return;
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 0f; // 2D
    }

    public void Begin()
    {
        if (_routine != null) return;

        _stopping = false;
        _globalMul = 1f;
        _aMul = 0f;
        _bMul = 0f;

        if (sourceA) sourceA.Stop();
        if (sourceB) sourceB.Stop();

        _routine = StartCoroutine(SequenceRoutine());
    }

    public void FadeOutAndStop()
    {
        if (_stopping) return;
        _stopping = true;

        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        if (_stopFadeRoutine != null) StopCoroutine(_stopFadeRoutine);
        _stopFadeRoutine = StartCoroutine(StopFadeRoutine());
    }

    public void StopImmediate()
    {
        _stopping = true;

        if (_routine != null) { StopCoroutine(_routine); _routine = null; }
        if (_stopFadeRoutine != null) { StopCoroutine(_stopFadeRoutine); _stopFadeRoutine = null; }

        if (sourceA) sourceA.Stop();
        if (sourceB) sourceB.Stop();

        _globalMul = 0f;
        _aMul = 0f;
        _bMul = 0f;
    }

    IEnumerator SequenceRoutine()
    {
        if (initialDelay > 0f)
            yield return new WaitForSecondsRealtime(initialDelay);

        // Start with first on A
        var clips = new[] { first, second, third };
        int idx = 0;

        // Ensure we have something to play
        if (AllNull(clips)) yield break;

        AudioSource current = sourceA;
        AudioSource next = sourceB;
        bool currentIsA = true;

        // Kick off first clip
        AudioClip startClip = NextNonNull(clips, ref idx);
        Play(current, startClip);
        SetMul(currentIsA, 1f); // current full
        SetMul(!currentIsA, 0f); // other silent

        while (!_stopping)
        {
            AudioClip curClip = current.clip;
            if (curClip == null)
                yield break;

            // When should we start the next clip?
            // We want:
            // - optional gap AFTER current ends (gapBetweenTracks)
            // - BUT crossfadeDuration of overlap before the next hits full
            //
            // So we start the next at: (clipLength + gap - crossfadeDuration)
            float leadTime = Mathf.Max(0f, curClip.length + gapBetweenTracks - crossfadeDuration);

            // Wait until it's time to start the crossfade
            float t = 0f;
            while (t < leadTime && !_stopping)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (_stopping) yield break;

            // Choose the next clip (looping through 1->2->3->1...)
            AudioClip nextClip = NextNonNull(clips, ref idx);
            if (nextClip == null) yield break;

            // Start next clip silent
            Play(next, nextClip);
            SetMul(!currentIsA, 0f);

            // Crossfade
            float cf = Mathf.Max(0.05f, crossfadeDuration);
            float cft = 0f;
            while (cft < cf && !_stopping)
            {
                cft += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(cft / cf);

                // current fades out, next fades in
                SetMul(currentIsA, 1f - a);
                SetMul(!currentIsA, a);

                yield return null;
            }
            if (_stopping) yield break;

            // Snap to final values
            SetMul(currentIsA, 0f);
            SetMul(!currentIsA, 1f);

            // Stop old source so it doesn't keep running silently
            current.Stop();

            // Swap roles
            (current, next) = (next, current);
            currentIsA = !currentIsA;

            // Now loop again; the "current" clip is already playing.
        }
    }

    IEnumerator StopFadeRoutine()
    {
        float start = _globalMul;
        float dur = Mathf.Max(0.0001f, fadeOutDuration);
        float t = 0f;

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            _globalMul = Mathf.Lerp(start, 0f, t / dur);
            yield return null;
        }

        _globalMul = 0f;
        if (sourceA) sourceA.Stop();
        if (sourceB) sourceB.Stop();
        _stopFadeRoutine = null;
    }

    void Play(AudioSource src, AudioClip clip)
    {
        if (!src || !clip) return;
        src.clip = clip;
        src.time = 0f;
        src.Play();
    }

    void SetMul(bool isA, float v)
    {
        if (isA) _aMul = v;
        else _bMul = v;
    }

    bool AllNull(AudioClip[] clips)
    {
        for (int i = 0; i < clips.Length; i++)
            if (clips[i] != null) return false;
        return true;
    }

    AudioClip NextNonNull(AudioClip[] clips, ref int idx)
    {
        // idx points to "next to play". We advance it each time.
        for (int tries = 0; tries < clips.Length; tries++)
        {
            AudioClip c = clips[idx % clips.Length];
            idx = (idx + 1) % clips.Length;
            if (c != null) return c;
        }
        return null;
    }
}
