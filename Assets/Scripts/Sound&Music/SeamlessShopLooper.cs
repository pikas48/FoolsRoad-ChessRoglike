using System.Collections;
using UnityEngine;

public class SeamlessShopLooper : MonoBehaviour
{
    [Header("Clip")]
    public AudioClip clip;

    [Header("Loop Crossfade")]
    [Tooltip("How long to overlap end->start. 0.05–0.25 is typical.")]
    [Min(0.01f)] public float loopCrossfadeSeconds = 0.12f;

    [Header("Audio Sources (2D, not looping)")]
    public AudioSource sourceA;
    public AudioSource sourceB;

    // Per-source mul (0..1), controlled internally for seam looping
    float _aMul = 0f;
    float _bMul = 0f;

    // Global mul (0..1), controlled by GameMusicDirector for shop<->battle crossfades
    float _globalMul = 0f;

    Coroutine _loopRoutine;
    bool _running;

    void Awake()
    {
        EnsureSources();
        Setup(sourceA);
        Setup(sourceB);
    }

    void EnsureSources()
    {
        if (sourceA != null && sourceB != null) return;

        var sources = GetComponents<AudioSource>();
        if (sources.Length >= 2)
        {
            sourceA = sources[0];
            sourceB = sources[1];
        }
        else
        {
            if (sources.Length == 1) sourceA = sources[0];
            if (sourceA == null) sourceA = gameObject.AddComponent<AudioSource>();
            sourceB = gameObject.AddComponent<AudioSource>();
        }
    }

    void Setup(AudioSource s)
    {
        if (!s) return;
        s.playOnAwake = false;
        s.loop = false;      // we do manual looping
        s.spatialBlend = 0f; // 2D
    }

    // Called by director every frame (or whenever volume changes)
    public void ApplyVolumes(float userVolume01, float baseVolume)
    {
        float v = Mathf.Clamp01(userVolume01) * Mathf.Clamp01(baseVolume) * _globalMul;

        if (sourceA) sourceA.volume = v * _aMul;
        if (sourceB) sourceB.volume = v * _bMul;
    }

    public void SetGlobalMultiplier(float m01) => _globalMul = Mathf.Clamp01(m01);
    public float GetGlobalMultiplier() => _globalMul;

    public bool IsRunning => _running;

    public void Play()
    {
        if (_running) return;
        if (clip == null) return;

        _running = true;

        if (_loopRoutine != null) StopCoroutine(_loopRoutine);
        _loopRoutine = StartCoroutine(LoopRoutine());
    }

    public void StopImmediate()
    {
        _running = false;

        if (_loopRoutine != null)
        {
            StopCoroutine(_loopRoutine);
            _loopRoutine = null;
        }

        if (sourceA) sourceA.Stop();
        if (sourceB) sourceB.Stop();

        _aMul = 0f;
        _bMul = 0f;
    }

    IEnumerator LoopRoutine()
    {
        // Start A at full local mul
        sourceA.clip = clip;
        sourceA.time = 0f;
        sourceA.Play();
        _aMul = 1f;
        _bMul = 0f;

        AudioSource current = sourceA;
        AudioSource next = sourceB;
        bool currentIsA = true;

        float cf = Mathf.Clamp(loopCrossfadeSeconds, 0.01f, Mathf.Max(0.01f, clip.length * 0.5f));
        float waitBefore = Mathf.Max(0f, clip.length - cf);

        while (_running)
        {
            // Wait until we approach the end
            yield return new WaitForSecondsRealtime(waitBefore);
            if (!_running) break;

            // Start next at beginning (silent)
            next.clip = clip;
            next.time = 0f;
            next.Play();
            SetLocalMul(!currentIsA, 0f);

            // Crossfade end->start
            float t = 0f;
            while (t < cf && _running)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(t / cf);

                SetLocalMul(currentIsA, 1f - a);
                SetLocalMul(!currentIsA, a);

                yield return null;
            }

            SetLocalMul(currentIsA, 0f);
            SetLocalMul(!currentIsA, 1f);
            current.Stop();

            (current, next) = (next, current);
            currentIsA = !currentIsA;
        }
    }

    void SetLocalMul(bool isA, float v)
    {
        if (isA) _aMul = v;
        else _bMul = v;
    }
}
